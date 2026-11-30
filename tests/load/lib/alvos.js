// Cada usuário virtual usa sempre a mesma das APIs, pelo número dele: metade dos usuários em cada uma, sem balanceador.
// O limite de envios é por instância (ADR 17), então um usuário preso a uma instância se comporta como em produção.
export const APIS = (__ENV.APIS || '').split(',').filter((api) => api.length > 0);

export function minhaApi() {
  return APIS[__VU % APIS.length];
}

export function primeiraApi() {
  return APIS[0];
}
