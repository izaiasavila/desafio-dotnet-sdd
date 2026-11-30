// Os cinco cenários da carga, um depois do outro, cada um com 20 usuários virtuais por 30 segundos (docs/arquitetura.md,
// Limites de desempenho). Cada cenário falha o comando se o p95 passar do limite ou se a taxa de erro passar de 1%.
// Erro é toda resposta com status diferente do esperado no cenário (201 no envio, 200 nos demais), além de falha de
// conexão e tempo esgotado. Um 429 conta como erro.
//
// Requisito: 005/FR-001 os cinco cenários em sequência, 20 usuários por 30 s, consultas sem pausa entre pedidos
// Requisito: 005/FR-002 p95 de 100 ms no envio, 200 ms na listagem e 50 ms no detalhe, no resumo e no download; erro abaixo de 1%
// Requisito: 005/FR-005 um token e um sub por usuário virtual, sempre na mesma API, metade em cada uma
// Requisito: 005/FR-006 cada envio é um documento novo no dia 2027-01-15, um por segundo por usuário, abaixo do limite de 100 por minuto
// Requisito: 005/FR-007 as consultas usam documentos, dias e emitentes da massa inicial
import http from 'k6/http';
import { sleep } from 'k6';
import { Counter, Rate } from 'k6/metrics';
import { token } from './lib/jwt.js';
import { minhaApi, primeiraApi } from './lib/alvos.js';
import { nfeNova } from './lib/xml.js';

const CHAVE = __ENV.CHAVE;
const NOMES = ['envio', 'listagem', 'detalhe', 'resumo', 'download'];
const LIMITES_PADRAO = { envio: 100, listagem: 200, detalhe: 50, resumo: 50, download: 50 };
const USUARIOS = 20;
const DURACAO = '30s';
const INTERVALO = 40;
const ERRO_MAXIMO = 0.01;

// Os limites podem ser baixados por variável de ambiente (LIMITE_DETALHE=1), só para provar que o comando falha.
function limite(nome) {
  const valor = Number(__ENV[`LIMITE_${nome.toUpperCase()}`]);
  return valor > 0 ? valor : LIMITES_PADRAO[nome];
}

const erros = new Rate('erros');
const enviosAceitos = new Counter('envios_aceitos');
const enviosCentavos = new Counter('envios_centavos');

export const options = {
  scenarios: Object.fromEntries(
    NOMES.map((nome, posicao) => [
      nome,
      {
        executor: 'constant-vus',
        vus: USUARIOS,
        duration: DURACAO,
        startTime: `${posicao * INTERVALO}s`,
        exec: nome,
        tags: { cenario: nome },
      },
    ]),
  ),
  thresholds: Object.fromEntries(
    NOMES.flatMap((nome) => [
      [`http_req_duration{cenario:${nome}}`, [`p(95)<${limite(nome)}`]],
      [`erros{cenario:${nome}}`, [`rate<${ERRO_MAXIMO}`]],
      // Sem um limite declarado o k6 não guarda a contagem por cenário; este nunca falha.
      [`http_reqs{cenario:${nome}}`, ['count>=0']],
    ]),
  ),
  summaryTrendStats: ['avg', 'p(95)', 'max'],
};

let tokenDoUsuario;

function cabecalhos() {
  if (!tokenDoUsuario) {
    tokenDoUsuario = token(`vu-${__VU}`, ['documents:read', 'documents:write', 'documents:xml'], CHAVE);
  }

  return { Authorization: `Bearer ${tokenDoUsuario}` };
}

function resultado(nome, resposta, esperado) {
  erros.add(resposta.status !== esperado, { cenario: nome });

  if (__ENV.DEPURAR && resposta.status !== esperado) {
    console.log(`${nome}: status ${resposta.status} em ${resposta.request.url.replace(/https?:\/\/[^/]+/, '')}`);
  }
}

// Lê, da massa inicial, identificadores e emitentes para o detalhe, o download e os filtros da listagem.
export function setup() {
  const base = primeiraApi();
  const headers = { Authorization: `Bearer ${token('preparo', ['documents:read'], CHAVE)}` };
  const ids = [];
  const emitentes = new Set();

  for (let dia = 1; dia <= 10 && ids.length < 1000; dia++) {
    const data = `2026-04-${String(dia).padStart(2, '0')}`;
    const resposta = http.get(`${base}/api/documents?issueDateFrom=${data}&issueDateTo=${data}&pageSize=100`, { headers, tags: { cenario: 'preparo' } });

    if (resposta.status !== 200) {
      throw new Error(`A massa inicial não respondeu ao preparo (status ${resposta.status}).`);
    }

    for (const item of resposta.json('items')) {
      ids.push(item.id);

      // Só o CNPJ vem em claro; o CPF do emitente vem mascarado (***.001.903-**) e não serve de filtro.
      if (/^[0-9]{14}$/.test(item.issuerDocument)) {
        emitentes.add(item.issuerDocument);
      }
    }
  }

  if (ids.length === 0) {
    throw new Error('A massa inicial está vazia.');
  }

  return { ids, emitentes: [...emitentes].slice(0, 50) };
}

export function envio() {
  const { xml, centavos } = nfeNova(__VU, __ITER);
  const resposta = http.post(`${minhaApi()}/api/documents`, { file: http.file(xml, 'nfe.xml', 'application/xml') }, { headers: cabecalhos() });

  resultado('envio', resposta, 201);

  if (resposta.status === 201) {
    enviosAceitos.add(1);
    enviosCentavos.add(centavos);
  }

  sleep(1);
}

export function listagem(dados) {
  const filtros = [
    'type=Nfe&issuerUf=PE&pageSize=20',
    'issueDateFrom=2026-04-10&issueDateTo=2026-04-16&pageSize=20',
    `issuer=${dados.emitentes[__ITER % dados.emitentes.length]}&pageSize=20`,
    'issueDateFrom=2026-04-01&pageSize=50',
  ];

  resultado('listagem', http.get(`${minhaApi()}/api/documents?${filtros[__ITER % filtros.length]}`, { headers: cabecalhos() }), 200);
}

export function detalhe(dados) {
  const id = dados.ids[(__VU * 31 + __ITER) % dados.ids.length];

  resultado('detalhe', http.get(`${minhaApi()}/api/documents/${id}`, { headers: cabecalhos() }), 200);
}

export function resumo() {
  const dia = String(1 + ((__VU + __ITER) % 30)).padStart(2, '0');
  const uf = __ITER % 2 === 0 ? '' : '&issuerUf=SP';

  resultado('resumo', http.get(`${minhaApi()}/api/summaries?date=2026-04-${dia}${uf}`, { headers: cabecalhos() }), 200);
}

export function download(dados) {
  const id = dados.ids[(__VU * 17 + __ITER) % dados.ids.length];

  resultado('download', http.get(`${minhaApi()}/api/documents/${id}/xml`, { headers: cabecalhos() }), 200);
}

export function handleSummary(data) {
  const valor = (metrica, campo) => data.metrics[metrica]?.values[campo];
  const cenarios = {};
  const linhas = [];

  for (const nome of NOMES) {
    const p95 = valor(`http_req_duration{cenario:${nome}}`, 'p(95)');
    const erro = valor(`erros{cenario:${nome}}`, 'rate');
    const pedidos = valor(`http_reqs{cenario:${nome}}`, 'count');
    const aprovado = p95 !== undefined && erro !== undefined && p95 < limite(nome) && erro < ERRO_MAXIMO;

    cenarios[nome] = { p95, erro, pedidos, limiteP95: limite(nome), aprovado };
    linhas.push(`${nome.padEnd(10)} p95 ${p95 === undefined ? 'sem dados' : `${p95.toFixed(1)} ms`} (limite ${limite(nome)} ms), erro ${erro === undefined ? '-' : `${(erro * 100).toFixed(2)}%`}, ${pedidos ?? 0} pedidos: ${aprovado ? 'aprovado' : 'REPROVADO'}`);
  }

  const resultadoFinal = {
    cenarios,
    envios: { aceitos: valor('envios_aceitos', 'count') ?? 0, centavos: valor('envios_centavos', 'count') ?? 0 },
  };

  return {
    stdout: `\n${linhas.join('\n')}\n`,
    [`${__ENV.SAIDA || '.'}/resultado-carga.json`]: JSON.stringify(resultadoFinal),
  };
}
