// Gera o XML de uma NF-e nova a cada envio da carga: chave, número e valor únicos, emissão em 2027-01-15, dia que não
// existe na massa inicial. A chave segue o formato do leiaute (44 posições); o dígito verificador não é conferido (ADR 19).
export const DIA_DA_CARGA = '2027-01-15';

const EMITENTE = '11222333000181';

function preencher(valor, tamanho) {
  return String(valor).padStart(tamanho, '0');
}

/** `usuario` é o número do usuário virtual e `iteracao` o da repetição dele; juntos dão um número único. */
export function nfeNova(usuario, iteracao) {
  const numero = usuario * 100000 + iteracao + 1;
  const centavos = 1000 + ((iteracao * 37 + usuario * 101) % 49000);
  const valor = `${Math.floor(centavos / 100)}.${preencher(centavos % 100, 2)}`;
  const chave = '26' + '2701' + EMITENTE + '55' + '001' + preencher(numero, 9) + '1' + '12345678' + '0';

  const xml =
    '<?xml version="1.0" encoding="UTF-8"?>' +
    '<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe" versao="4.00"><NFe>' +
    `<infNFe Id="NFe${chave}">` +
    `<ide><mod>55</mod><serie>1</serie><nNF>${numero}</nNF><dhEmi>${DIA_DA_CARGA}T12:00:00-03:00</dhEmi></ide>` +
    `<emit><CNPJ>${EMITENTE}</CNPJ><xNome>Empresa Carga</xNome><enderEmit><UF>PE</UF></enderEmit></emit>` +
    `<total><ICMSTot><vNF>${valor}</vNF></ICMSTot></total>` +
    '</infNFe></NFe></nfeProc>';

  return { xml, centavos };
}
