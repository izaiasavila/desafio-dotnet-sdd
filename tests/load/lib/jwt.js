// JWT HS256 para os usuários virtuais. A chave de assinatura vem da execução (variável de ambiente), nunca de arquivo.
import crypto from 'k6/crypto';
import encoding from 'k6/encoding';

const EMISSOR = 'dotnet-user-jwts';
const AUDIENCIA = 'http://localhost:5080';

function parte(objeto) {
  return encoding.b64encode(JSON.stringify(objeto), 'rawurl');
}

/** Monta o token de um cliente, com `sub` próprio e os escopos dados (uma claim `scope` separada por espaço). */
export function token(sub, escopos, chaveBase64) {
  const agora = Math.floor(Date.now() / 1000);
  const corpo = parte({ alg: 'HS256', typ: 'JWT' }) + '.' + parte({
    sub,
    iss: EMISSOR,
    aud: AUDIENCIA,
    scope: escopos.join(' '),
    iat: agora,
    nbf: agora - 5,
    exp: agora + 3600,
  });
  const chave = encoding.b64decode(chaveBase64, 'std');
  const assinatura = crypto.hmac('sha256', chave, corpo, 'binary');

  return corpo + '.' + encoding.b64encode(assinatura, 'rawurl');
}
