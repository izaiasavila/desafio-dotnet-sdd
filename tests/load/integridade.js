// Prova de integridade depois da carga: todo documento que o cenário de envio teve aceito (201) entra no resumo do dia
// dos envios, e o valor total bate, depois de passar por 2 APIs e 2 Workers. Espera até 2 minutos pelo Worker.
//
// Requisito: 005/FR-011 contagem e valor do resumo do dia 2027-01-15 iguais aos envios aceitos, esperando até 120 s
// Requisito: 005/FR-013 falha com código diferente de zero e mostra o esperado e o encontrado
import http from 'k6/http';
import exec from 'k6/execution';
import { sleep } from 'k6';
import { token } from './lib/jwt.js';
import { primeiraApi } from './lib/alvos.js';
import { DIA_DA_CARGA } from './lib/xml.js';

const ESPERA_MAXIMA_SEGUNDOS = 120;

export const options = { vus: 1, iterations: 1 };

// ESPERADO_EXTRA existe só para o controle negativo: soma um documento fantasma à contagem esperada.
const resultado = JSON.parse(open(`${__ENV.SAIDA || '.'}/resultado-carga.json`));
const esperadoQuantidade = resultado.envios.aceitos + Number(__ENV.ESPERADO_EXTRA || 0);
const esperadoCentavos = resultado.envios.centavos;

export default function () {
  const headers = { Authorization: `Bearer ${token('integridade', ['documents:read'], __ENV.CHAVE)}` };
  const inicio = Date.now();
  let quantidade = -1;
  let centavos = -1;

  while ((Date.now() - inicio) / 1000 < ESPERA_MAXIMA_SEGUNDOS) {
    const resposta = http.get(`${primeiraApi()}/api/summaries?date=${DIA_DA_CARGA}`, { headers });

    if (resposta.status === 200) {
      const resumo = resposta.json();
      quantidade = resumo.totalCount;
      centavos = Math.round(resumo.totalAmount * 100);

      if (quantidade === esperadoQuantidade && centavos === esperadoCentavos) {
        console.log(`Integridade do resumo: ${quantidade} documentos e ${(centavos / 100).toFixed(2)} no resumo, iguais aos envios aceitos (${Math.round((Date.now() - inicio) / 1000)} s de espera)`);
        return;
      }
    }

    sleep(2);
  }

  console.log(`Integridade do resumo: esperado ${esperadoQuantidade} documentos e ${(esperadoCentavos / 100).toFixed(2)}, encontrado ${quantidade} documentos e ${(centavos / 100).toFixed(2)} depois de ${ESPERA_MAXIMA_SEGUNDOS} s`);
  exec.test.abort('A prova de integridade do resumo não bateu.');
}
