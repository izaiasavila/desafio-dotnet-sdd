# Checklist de segurança: Ingestão de documentos

**Objetivo**: avaliar se os requisitos de segurança e de proteção de dados pessoais da ingestão estão completos, claros, consistentes e verificáveis, para a revisão do PR
**Criado em**: 2026-11-30
**Feature**: [spec.md](../spec.md)

**Nota**: este checklist é gerado pelo comando `/speckit-checklist` a partir do contexto e dos requisitos da feature.
**Responsável pela revisão**: este checklist é um artefato de revisão da qualidade dos requisitos e pertence a quem revisa. Marque um item com `[x]` só quando quem revisa concluir que o critério de qualidade do requisito foi atendido.
**Significado da marcação**: `[x]` quer dizer que o critério foi revisado e atendido quanto à qualidade do requisito. Não quer dizer que a implementação está concluída.

**Escopo**: cifra do XML, CPF fora do XML, chave de acesso mascarada, evento sem dado pessoal, logs e mensagens de erro, leitura de XML, segredos e limite de envios. **Profundidade**: padrão. **Público**: revisão do PR.

## Cifra do XML

- [ ] CHK001 Os requisitos dizem o que a cifra deve garantir (confidencialidade, integridade e vínculo ao documento) sem depender do algoritmo escolhido? [Clarity, Spec §FR-019]
- [ ] CHK002 O requisito de decifrar idêntico ao arquivo e de recusar conteúdo copiado para outro documento é mensurável? [Measurability, Spec §FR-019, SC-005]
- [ ] CHK003 Está definido o que acontece quando a chave que cifrou um documento não está mais na configuração? [Gap, Edge Case]
  - _Achado do agente: lacuna real. Acrescentada premissa na spec (a resposta é da 003, que decifra)._
- [ ] CHK004 A exclusão da rotação de chaves e da recifra está explícita, e o que o sistema guarda para permitir a troca da chave ativa está definido? [Assumption, Spec §Assumptions]
- [ ] CHK005 Existe requisito ou aviso sobre perda das chaves e backup, dado que XMLs cifrados com chave perdida ficam ilegíveis? [Gap, Spec §FR-027]
  - _Achado do agente: lacuna real. Acrescentada premissa na spec e aviso previsto no README._

## CPF fora do XML e chave de acesso

- [ ] CHK006 "Valor de busca que não revela o número" tem um critério verificável, e não só a descrição da intenção? [Measurability, Spec §FR-021]
- [ ] CHK007 A forma mascarada do CPF está definida com o formato, e não só nomeada? [Clarity, Spec §FR-021]
  - _Achado do agente: o formato só estava no ADR 8. FR-021 passou a trazer `***.456.789-**`._
- [ ] CHK008 A regra que decide se a chave contém CPF é a mesma em FR-022, no modelo de dados e na arquitetura? [Consistency, Spec §FR-022]
- [ ] CHK009 Todos os lugares onde um CPF poderia aparecer fora do XML cifrado estão enumerados (colunas, chave, resposta, evento, log, mensagem de erro)? [Coverage, Spec §FR-021, FR-028]
- [ ] CHK010 A normalização do CPF e do CNPJ é compatível com a recusa de CNPJ em letras minúsculas? [Conflict, Spec §FR-023, Edge Cases]
  - _Achado do agente: conflito real entre FR-023 (letras maiúsculas) e a recusa de CNPJ minúsculo. FR-023 e o modelo de dados agora só retiram a pontuação._
- [ ] CHK011 O requisito de que o CNPJ fica em claro está justificado (CNPJ não é dado pessoal) e não conflita com o CNPJ de empresário individual? [Assumption, Spec §FR-021]

## Evento

- [ ] CHK012 Os cinco campos do evento e a ausência de dado pessoal podem ser verificados objetivamente? [Measurability, Spec §FR-024]
- [ ] CHK013 Está definido o que acontece com o evento quando a gravação do documento falha, e o inverso? [Coverage, Spec §FR-008]
- [ ] CHK014 O requisito de que nada é publicado nesta feature é verificável e não conflita com o ROADMAP? [Consistency, Spec §FR-025]

## Logs e mensagens de erro

- [ ] CHK015 "Não aparecem em log" cobre todos os níveis de log e as exceções registradas? [Completeness, Spec §FR-028]
- [ ] CHK016 A regra de que a mensagem do 422 cita o caminho do campo e nunca o valor é testável? [Measurability, Spec §FR-011]
- [ ] CHK017 O que pode aparecer em log (identificadores, identidade de quem chamou, rastreio) está definido, e não só o que não pode? [Gap, Spec §FR-028]
- [ ] CHK018 O formato do corpo de erro está definido para todos os erros desta feature, e os códigos de erro são estáveis para quem integra? [Completeness, Spec §FR-018]

## Leitura de XML

- [ ] CHK019 Os requisitos tratam entidades internas e expansão de entidade, além de DTD e entidade externa? [Coverage, Spec §FR-012]
- [ ] CHK020 O limite de 1 MiB do arquivo e o limite do documento lido são coerentes entre si? [Consistency, Spec §FR-018, FR-012]
- [ ] CHK021 O requisito sobre a codificação do XML está explícito, ou é uma premissa registrada? [Assumption, Spec §Edge Cases]

## Segredos e configuração

- [ ] CHK022 Os segredos da feature estão enumerados (chaves de cifra, chave de busca, credenciais do banco) com onde podem e não podem ficar? [Completeness, Spec §FR-027, FR-028]
- [ ] CHK023 O tamanho exigido das chaves está no requisito, e não só no contrato? [Clarity, Spec §FR-027]
  - _Achado do agente: o tamanho só estava no contrato. FR-027 passou a dizer 32 bytes._
- [ ] CHK024 O requisito de que o repositório não tem segredos é verificável por um critério objetivo? [Measurability, Spec §FR-028]

## Limite de envios e autorização

- [ ] CHK025 A janela do limite (fixa, por instância) e o valor do `Retry-After` estão definidos nos requisitos? [Clarity, Spec §FR-026]
- [ ] CHK026 A limitação de o limite ser por instância, e não global, está registrada como premissa? [Assumption, Spec §Assumptions]
- [ ] CHK027 Está definido o que acontece com um token válido que não traz a claim que identifica o cliente? [Gap, Edge Case, Spec §FR-026]
  - _Achado do agente: lacuna real. Decidido o menor comportamento: partição única compartilhada, registrado nas premissas._
- [ ] CHK028 Os requisitos de 401 e 403 no envio dizem que nada é gravado nem contado? [Coverage, Spec §FR-001, FR-026]
- [ ] CHK029 O risco de as respostas 200 e 409 revelarem a existência de um documento a quem tem o escopo de escrita está registrado como aceito? [Assumption, Spec §FR-005, FR-006]
  - _Achado do agente: risco aceito, registrado nas premissas._

## Notas

- Marque um item com `[x]` só depois que a revisão confirmar que o critério de qualidade do requisito foi atendido
- Deixe desmarcados os itens que ainda pedem esclarecimento, correção ou avaliação de quem revisa
- O `/speckit-implement` lê o estado das caixas como um gate e não pode alterar as marcações
- `checklists/requirements.md` tem um ciclo de vida próprio, mantido pelo `/speckit-specify` e pelo `/speckit-clarify`
- Registre comentários e achados junto do item
- Os itens são numerados em sequência para facilitar a referência
