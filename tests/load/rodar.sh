#!/usr/bin/env bash
# Comando da carga (specs/005-qualidade-e-performance/contracts/carga.md).
# Recria um ambiente próprio de carga no PostgreSQL e no RabbitMQ do Compose, semeia a massa inicial, sobe 2 APIs e 2 Workers
# em Release, roda os cinco cenários com o k6 e grava a evidência. Nunca toca o banco nem o vhost de desenvolvimento.
#
# Uso: tests/load/rodar.sh [--quantidade N] [--sem-massa]
# Códigos de saída: 0 aprovado; 1 limite de p95 ou de erro; 2 pré-condição ou preparação; 3 integridade; 4 evidência com dado proibido.
set -u

RAIZ=$(cd "$(dirname "$0")/../.." && pwd)
cd "$RAIZ" || exit 2

QUANTIDADE=100000
SO_PRE_CONDICOES=0
while [ $# -gt 0 ]; do
  case "$1" in
    --quantidade) QUANTIDADE=${2:-}; shift 2 ;;
    --sem-massa) SO_PRE_CONDICOES=1; shift ;;
    *) echo "Argumento desconhecido: $1" >&2; exit 2 ;;
  esac
done
case "$QUANTIDADE" in ''|*[!0-9]*) echo "--quantidade pede um número" >&2; exit 2 ;; esac

BANCO=fiscal_documents_carga
VHOST=carga
PORTA_API_1=5081
PORTA_API_2=5082
PORTA_WORKER_1=5091
PORTA_WORKER_2=5092
IMAGEM_K6=grafana/k6:1.4.2
EVIDENCIA=${EVIDENCIA:-"$RAIZ/specs/005-qualidade-e-performance/evidencias/carga.txt"}
TRABALHO="$RAIZ/tests/load/.execucao"
PIDS=()
CODIGO=0

falhar() {
  echo "$2" >&2
  CODIGO=$1
  exit "$1"
}

psql_admin() {
  docker compose exec -T postgres psql -U postgres -v ON_ERROR_STOP=1 -q -t -A "$@"
}

limpar() {
  local saida=$?
  [ "$CODIGO" -ne 0 ] && saida=$CODIGO
  trap - EXIT
  for pid in "${PIDS[@]:-}"; do
    [ -n "$pid" ] && kill "$pid" 2>/dev/null
  done
  sleep 1
  psql_admin -c "DROP DATABASE IF EXISTS $BANCO WITH (FORCE)" >/dev/null 2>&1
  docker compose exec -T rabbitmq rabbitmqctl delete_vhost "$VHOST" >/dev/null 2>&1
  rm -rf "$TRABALHO"
  exit "$saida"
}
trap limpar EXIT

# ---------- Pré-condições (código 2) ----------
for comando in docker dotnet python3 openssl curl; do
  command -v "$comando" >/dev/null 2>&1 || falhar 2 "Falta o comando $comando no PATH."
done

docker compose exec -T postgres pg_isready -U postgres >/dev/null 2>&1 || falhar 2 "O PostgreSQL do Compose não está no ar. Rode: docker compose up -d --wait"
docker compose exec -T rabbitmq rabbitmq-diagnostics -q ping >/dev/null 2>&1 || falhar 2 "O RabbitMQ do Compose não está no ar. Rode: docker compose up -d --wait"

for porta in $PORTA_API_1 $PORTA_API_2 $PORTA_WORKER_1 $PORTA_WORKER_2; do
  if python3 -c "import socket,sys; s=socket.socket(); sys.exit(0 if s.connect_ex(('127.0.0.1', $porta)) != 0 else 1)"; then
    :
  else
    falhar 2 "A porta $porta já está em uso."
  fi
done

if command -v k6 >/dev/null 2>&1; then
  K6_LOCAL=1
  K6_VERSAO=$(k6 version | head -1)
else
  K6_LOCAL=0
  docker image inspect "$IMAGEM_K6" >/dev/null 2>&1 || docker pull -q "$IMAGEM_K6" >/dev/null 2>&1 || falhar 2 "Falta o k6: instale o binário ou deixe o Docker baixar $IMAGEM_K6."
  K6_VERSAO="$IMAGEM_K6"
fi

[ "$SO_PRE_CONDICOES" -eq 1 ] && { echo "Pré-condições conferidas."; exit 0; }

# ---------- Máquina e chaves da execução ----------
descrever_maquina() {
  local processador nucleos memoria
  if [ "$(uname -s)" = Darwin ]; then
    processador=$(sysctl -n machdep.cpu.brand_string)
    nucleos=$(sysctl -n hw.ncpu)
    memoria=$(( $(sysctl -n hw.memsize) / 1073741824 ))
  else
    processador=$(grep -m1 'model name' /proc/cpuinfo | cut -d: -f2 | sed 's/^ *//')
    nucleos=$(nproc)
    memoria=$(( $(awk '/MemTotal/ {print $2}' /proc/meminfo) / 1048576 ))
  fi
  echo "sistema       $(uname -sr) ($(uname -m))"
  echo "processador   $processador, $nucleos núcleos"
  echo "memória       $memoria GB"
  echo ".NET          $(dotnet --version)"
  echo "Docker        $(docker version --format '{{.Server.Version}}' 2>/dev/null)"
  echo "k6            $K6_VERSAO"
}

# As chaves existem só nas variáveis de ambiente desta execução: nunca vão para arquivo, log nem evidência.
CHAVE_ASSINATURA=$(openssl rand -base64 32)
export Encryption__Keys__k1=$(openssl rand -base64 32)
export Encryption__ActiveKeyId=k1
export Encryption__IndexKey=$(openssl rand -base64 32)
export Authentication__Schemes__Bearer__SigningKeys__0__Issuer=dotnet-user-jwts
export Authentication__Schemes__Bearer__SigningKeys__0__Value=$CHAVE_ASSINATURA
export Authentication__Schemes__Bearer__SigningKeys__0__Length=32
export ConnectionStrings__FiscalDocuments="Host=localhost;Database=$BANCO;Username=postgres;Password=postgres"
export ConnectionStrings__RabbitMq="amqp://guest:guest@localhost:5672/$VHOST"
export Messaging__Prefix=carga
export ASPNETCORE_ENVIRONMENT=Development
export Logging__LogLevel__Default=Warning

mkdir -p "$TRABALHO"
chmod 700 "$TRABALHO"

# ---------- Ambiente próprio: recria o banco e o vhost da carga ----------
echo "== Recriando o banco $BANCO e o vhost $VHOST"
psql_admin -c "DROP DATABASE IF EXISTS $BANCO WITH (FORCE)" >/dev/null || falhar 2 "Não consegui apagar o banco $BANCO."
psql_admin -c "CREATE DATABASE $BANCO" >/dev/null || falhar 2 "Não consegui criar o banco $BANCO."
docker compose exec -T rabbitmq rabbitmqctl delete_vhost "$VHOST" >/dev/null 2>&1
docker compose exec -T rabbitmq rabbitmqctl add_vhost "$VHOST" >/dev/null || falhar 2 "Não consegui criar o vhost $VHOST."
docker compose exec -T rabbitmq rabbitmqctl set_permissions -p "$VHOST" guest ".*" ".*" ".*" >/dev/null || falhar 2 "Não consegui dar acesso ao vhost $VHOST."

# ---------- Compilação e massa inicial ----------
echo "== Compilando em Release"
for projeto in src/FiscalDocuments.Api src/FiscalDocuments.Worker tests/FiscalDocuments.LoadSeed; do
  dotnet build -c Release -v q --nologo "$projeto" >"$TRABALHO/build.log" 2>&1 || { tail -20 "$TRABALHO/build.log" >&2; falhar 2 "A compilação de $projeto falhou."; }
done

echo "== Semeando $QUANTIDADE documentos"
SEMENTE=$(dotnet run -c Release --no-build --project tests/FiscalDocuments.LoadSeed -- --quantidade "$QUANTIDADE") || falhar 2 "A massa inicial falhou: $SEMENTE"
echo "$SEMENTE"

# ---------- 2 APIs e 2 Workers ----------
iniciar() {
  local projeto=$1 dll=$2 log=$3
  shift 3
  ( cd "$RAIZ/src/$projeto/bin/Release/net10.0" && exec env "$@" dotnet "$dll" >"$TRABALHO/$log" 2>&1 ) &
  PIDS+=($!)
}

echo "== Subindo 2 APIs e 2 Workers"
iniciar FiscalDocuments.Api FiscalDocuments.Api.dll api-1.log ASPNETCORE_URLS=http://127.0.0.1:$PORTA_API_1
iniciar FiscalDocuments.Api FiscalDocuments.Api.dll api-2.log ASPNETCORE_URLS=http://127.0.0.1:$PORTA_API_2
iniciar FiscalDocuments.Worker FiscalDocuments.Worker.dll worker-1.log Worker__Health__Port=$PORTA_WORKER_1
iniciar FiscalDocuments.Worker FiscalDocuments.Worker.dll worker-2.log Worker__Health__Port=$PORTA_WORKER_2

for porta in $PORTA_API_1 $PORTA_API_2 $PORTA_WORKER_1 $PORTA_WORKER_2; do
  pronto=0
  for _ in $(seq 1 90); do
    if [ "$(curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:$porta/health/ready")" = 200 ]; then pronto=1; break; fi
    sleep 1
  done
  [ "$pronto" -eq 1 ] || falhar 2 "O processo da porta $porta não ficou pronto em 90 s."
done

# ---------- k6 ----------
executar_k6() {
  local script=$1
  if [ "$K6_LOCAL" -eq 1 ]; then
    CHAVE=$CHAVE_ASSINATURA SAIDA=$TRABALHO DEPURAR=${DEPURAR:-} ESPERADO_EXTRA=${ESPERADO_EXTRA:-} APIS="http://127.0.0.1:$PORTA_API_1,http://127.0.0.1:$PORTA_API_2" \
      k6 run --quiet --no-usage-report "$RAIZ/tests/load/$script"
  else
    local rede=(--add-host host.docker.internal:host-gateway) host=host.docker.internal
    if [ "$(uname -s)" = Linux ]; then rede=(--network host); host=127.0.0.1; fi
    CHAVE=$CHAVE_ASSINATURA LIMITE_ENVIO=${LIMITE_ENVIO:-} LIMITE_LISTAGEM=${LIMITE_LISTAGEM:-} LIMITE_DETALHE=${LIMITE_DETALHE:-} \
    LIMITE_RESUMO=${LIMITE_RESUMO:-} LIMITE_DOWNLOAD=${LIMITE_DOWNLOAD:-} DEPURAR=${DEPURAR:-} ESPERADO_EXTRA=${ESPERADO_EXTRA:-} \
      docker run --rm "${rede[@]}" -v "$RAIZ/tests/load:/load:ro" -v "$TRABALHO:/saida" -w /load \
        -e CHAVE -e LIMITE_ENVIO -e LIMITE_LISTAGEM -e LIMITE_DETALHE -e LIMITE_RESUMO -e LIMITE_DOWNLOAD -e DEPURAR -e ESPERADO_EXTRA \
        -e SAIDA=/saida -e "APIS=http://$host:$PORTA_API_1,http://$host:$PORTA_API_2" \
        "$IMAGEM_K6" run --quiet --no-usage-report "/load/$script"
  fi
}

echo "== Rodando os cinco cenários (cerca de 3 minutos)"
executar_k6 cenarios.js
CODIGO_K6=$?
[ -f "$TRABALHO/resultado-carga.json" ] || falhar 2 "O k6 não gravou o resultado da carga (código $CODIGO_K6)."

# ---------- Integridade (código 3) ----------
# Todo documento aceito durante a carga entra no resumo uma vez só, sem evento pendente e sem mensagem nas filas de erro e de rejeitadas.
echo "== Conferindo a integridade (espera até 2 minutos pelos Workers)"
SAIDA_INTEGRIDADE=$(executar_k6 integridade.js 2>&1)
CODIGO_RESUMO=$?
LINHA_RESUMO=$(echo "$SAIDA_INTEGRIDADE" | sed -n 's/.*msg="\(Integridade do resumo:[^"]*\)".*/\1/p' | tail -1)
[ -n "$LINHA_RESUMO" ] || LINHA_RESUMO="Integridade do resumo: o script não terminou (código $CODIGO_RESUMO)"

PENDENTES=$(psql_admin -d "$BANCO" -c "SELECT count(*) FROM outbox_messages WHERE sent_at IS NULL" 2>/dev/null | tr -d '[:space:]')
[ -n "$PENDENTES" ] || PENDENTES=desconhecido

mensagens_na_fila() {
  curl -s -u guest:guest "http://localhost:15672/api/queues/$VHOST/$1" | python3 -c 'import json,sys
try:
    print(json.load(sys.stdin)["messages"])
except Exception:
    print("desconhecido")'
}
EM_ERRO=$(mensagens_na_fila carga.summary.error)
REJEITADAS=$(mensagens_na_fila carga.summary.rejected)

INTEGRIDADE_OK=1
[ "$CODIGO_RESUMO" -eq 0 ] || INTEGRIDADE_OK=0
[ "$PENDENTES" = 0 ] || INTEGRIDADE_OK=0
[ "$EM_ERRO" = 0 ] || INTEGRIDADE_OK=0
[ "$REJEITADAS" = 0 ] || INTEGRIDADE_OK=0

# ---------- Evidência ----------
{
  echo "# Carga da 005    Data: $(date +%F)"
  echo
  echo "## Máquina"
  descrever_maquina
  echo
  echo "## Massa inicial"
  echo "$SEMENTE"
  echo
  echo "## Cenários (20 usuários virtuais por 30 s, 2 APIs e 2 Workers)"
  python3 - "$TRABALHO/resultado-carga.json" <<'PY'
import json, sys
dados = json.load(open(sys.argv[1]))
print(f"{'cenário':<10} {'p95 (ms)':>9} {'limite (ms)':>12} {'erro':>7} {'pedidos':>8}  resultado")
for nome, c in dados["cenarios"].items():
    p95 = "-" if c["p95"] is None else f"{c['p95']:.1f}"
    erro = "-" if c["erro"] is None else f"{c['erro'] * 100:.2f}%"
    print(f"{nome:<10} {p95:>9} {c['limiteP95']:>12} {erro:>7} {c.get('pedidos') or 0:>8}  {'aprovado' if c['aprovado'] else 'reprovado'}")
print()
print(f"envios aceitos (201): {dados['envios']['aceitos']}, soma: {dados['envios']['centavos'] / 100:.2f}")
PY
  echo
  echo "## Integridade"
  echo "$LINHA_RESUMO"
  echo "eventos pendentes no outbox: $PENDENTES"
  echo "mensagens em ${VHOST}.summary.error: $EM_ERRO"
  echo "mensagens em ${VHOST}.summary.rejected: $REJEITADAS"
  echo
  if [ "$INTEGRIDADE_OK" -eq 1 ] && [ "$CODIGO_K6" -eq 0 ]; then echo "## Resultado"; echo "APROVADO"; else echo "## Resultado"; echo "REPROVADO"; fi
} > "$EVIDENCIA"

# O que não pode aparecer na evidência: token, chave, nome de usuário ou nome da máquina (FR-009, FR-010, SC-007).
for proibido in "eyJ" "$CHAVE_ASSINATURA" "$Encryption__Keys__k1" "$Encryption__IndexKey" "$(whoami)" "$(hostname)" "$(hostname -s)"; do
  if [ -n "$proibido" ] && grep -qF -- "$proibido" "$EVIDENCIA"; then
    rm -f "$EVIDENCIA"
    falhar 4 "A evidência traria um dado que não pode aparecer; ela foi apagada."
  fi
done

cat "$EVIDENCIA"

[ "$INTEGRIDADE_OK" -eq 1 ] || falhar 3 "A integridade não bateu. Veja a seção Integridade acima: esperado e encontrado."
[ "$CODIGO_K6" -eq 0 ] || falhar 1 "Um limite da carga foi ultrapassado (código do k6: $CODIGO_K6). Veja o cenário reprovado acima."
