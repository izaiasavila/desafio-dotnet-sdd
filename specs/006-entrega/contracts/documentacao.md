# Contrato dos testes de documentação

## Links (`DocumentationLinksTests`)

- Lê `README.md` e `docs/estudo-de-caso/*.md`.
- Todo link `[texto](destino)` que não começa por `http`, `https` ou `mailto` precisa levar a um arquivo ou pasta que existe, relativo ao arquivo que tem o link.
- Com `#âncora`, o arquivo de destino (o próprio, se o destino é só `#âncora`) precisa ter um título cuja âncora do GitHub seja essa: minúsculas, espaço vira hífen, qualquer caractere que não seja letra, dígito ou hífen sai.
- Falha lista cada link quebrado com o arquivo e a linha.

## Repositório público (`PublicRepositoryTests`)

- Lista os arquivos de `git ls-files` (texto, sem binários) e procura o prefixo de pasta pessoal do macOS, do Linux e do Windows e endereço de e-mail.
- Permitidos: `noreply@anthropic.com` e `*@users.noreply.github.com`.
- A mensagem da falha diz o arquivo e a linha, sem repetir o texto achado.
- Os segredos continuam na verificação `001/FR-013`.

## Números do estudo de caso (`CaseStudyNumbersTests`)

- Todo número entre crases em `docs/estudo-de-caso/leitura.md` precisa existir em `metricas.md`, em `metricas-medicao.md` ou entre as contagens de `intervencoes.md` (linhas, e linhas por tipo).
- Um número que não existe falha com o texto em volta.
