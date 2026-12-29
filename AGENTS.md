# AGENTS.md

## Project Overview

Aplicação de console que lê um dump XML do MediaWiki (Genshin Impact Fandom), identifica o tipo de cada página pelo wikitext, converte-a em DTO e grava arrays JSON divididos em arquivos por tipo.

O `README.md` está desatualizado em relação ao código: cita `src/Worker/Worker.csproj`, que não existe, e saída em pastas alfabéticas, que não é a implementada. Em caso de divergência, siga o código e os testes.

## Tech Stack

- C# / .NET 10 (`net10.0`), SDK fixado em `global.json`, com `Nullable` e `ImplicitUsings` habilitados.
- `System.Text.Json`: configuração e serialização da saída.
- `Newtonsoft.Json` 13.0.3: leitura da ignore list, atributos em DTOs e `OutputSink` (sem uso no fluxo atual).
- Testes: NUnit 3.14, NUnit3TestAdapter e coverlet.

Comandos, a partir da raiz:

```bash
dotnet build "Genshin Wiki Parser.sln"
dotnet test "Genshin Wiki Parser.sln"
dotnet run -c Release --project "Genshin Wiki Parser/Genshin Wiki Parser.csproj" -- --input "<dump.xml>" --out "<pasta>"
```

Outras opções: `--reader-queue` e `--reader-batch`. `--input` relativo é resolvido a partir da pasta do executável; `--out` relativo, a partir do diretório corrente.

## Architecture

```text
Program -> MediaWikiFilter.Process
  MediaWikiPageReader   leitura do XML em streaming, com filtro por título
  ReadAheadPipeline     thread de leitura + parse na thread chamadora, em lotes e em ordem
  *Service.Set          tenta cada tipo em sequência; o primeiro que aceita encerra a busca
    *Parser.TryParse    wikitext -> DTO, ou null
  MultiSinkExporter     após ler todas as páginas, um SharedArraySink por tipo
  -> ExportReport       contagens que Program imprime com ExportSummary
```

- A ordem dos services em `MediaWikiFilter` faz parte do comportamento: personagem jogável, arma, artefato, NPC, inimigo, facção, livro, local, item, mobília, quest.
- `PlayableCharacterService` mantém estado: associa as partes ao personagem em qualquer ordem de leitura. Por isso a exportação só ocorre no final e o parse tem um único consumidor.
  - Gera registro a página com `Character Tabs` ou `CharacterTabs`, sem `/` no título, com `Character Infobox` e `type` que não contém `NPC`.
  - São partes: `/Profile` ou, na falta dele, `/Lore` (Lore), `/Storyline` (History e o que faltar em Lore), `/Voice-Overs`, `/Companion` e as páginas de namecard com `group = Character Namecards`. O namecard é associado pelo campo `namecard` do infobox do personagem e, se ele estiver vazio, pelo nome antes de `:`.
  - `Set` devolve `true` quando a página não deve seguir para os outros services. `/Companion` e namecards devolvem `false`, porque também são exportados como mobília e item.
- `ExportSummary` avisa na saída de erro quando um tipo ou uma parte de personagem sai com zero itens, sinal de mudança de formato na wiki. O código de saída não muda.
- `readerQueueBatches = 0` desliga a thread de leitura. Os dois modos devem gerar a mesma saída.

## Main Components

Caminhos relativos a `Genshin Wiki Parser/`:

| Local | Responsabilidade |
| --- | --- |
| `Parsers/<Tipo>/` | Parsers estáticos por entidade |
| `Services/` | Associação do DTO à página e leitor do dump |
| `Services/Sink/` | Exportação; `SharedArraySink` fica em `ShardedArraySink.cs` |
| `Models/` | DTOs derivados de `BaseDto` e modelos do XML |
| `Helpers/TextHelper.cs` | Limpeza de wikitext e extração de templates, campos e seções |
| `RegexPatterns/` | Regex compartilhadas |
| `Constants/` | Nomes de templates, campos e marcadores da wiki |
| `Configuration/`, `Settings/` | JSONs de configuração e suas classes |
| `IgnoreList.json` | Títulos e palavras-chave ignorados |

Em `Genshin Wiki Parser.Tests/` ficam os testes, o dump sintético (`Fixtures/mini-dump.xml`) e os snapshots. `tools/compare-output.ps1` compara duas pastas de saída por SHA-256.

## Project Conventions

- Namespace raiz `Genshin.Wiki.Parser`; `Constants` e `Constants.Fields` são importados em `GlobalUsings.cs`.
- Parsers expõem `TryParse` e retornam `null` quando a página não corresponde ao tipo ou não tem dados mínimos.
- DTOs de entidade definem `ObjectType` no construtor.
- Regex fixas usam `[GeneratedRegex]`; as que dependem do nome de um template ou seção usam o cache de `DynamicPatterns`.
- Tipos explícitos predominam sobre `var`. Comentários em português, identificadores em inglês.
- Testes seguem `Should_<Resultado>_When_<Condição>`; o prefixo `Quirk_` marca bugs conhecidos preservados.
- Commits usam prefixos como `feat:`, `fix:`, `perf:` e `test:`, com descrição em português.

## Instructions for AI Assistants

- Preserve a arquitetura e a ordem de processamento descritas acima. Não paralelize o parse sem tratar o estado de `PlayableCharacterService`.
- Não altere contratos externos sem validação do usuário: argumentos de linha de comando, chaves dos JSONs de configuração, nomes dos arquivos (`<key>_NN.txt`) e propriedades do JSON gerado.
- `ObjectType` é gravado como número. Não reordene `ObjectTypeEnum`; acrescente valores no final.
- A saída usa `System.Text.Json`, então os atributos do Newtonsoft nos DTOs não têm efeito nela (`Id` e `ObjectType` são exportados). Trocar esses atributos muda a saída.
- `shouldShard`, `shardMode` e `maxShardCount` são carregados, mas o exportador não os usa. A divisão segue os limites de `export-settings.json`.
- Para um novo tipo: DTO, valor em `ObjectTypeEnum`, constantes, parser, service, chamada em `MediaWikiFilter`, registro em `parser-registrations.json` e páginas no mini-dump com seus snapshots.
- Rode os testes após mudar código. Só regenere snapshots (`UPDATE_SNAPSHOTS=1`) quando a mudança de saída for intencional, e revise o diff.
- Não corrija comportamentos cobertos por testes `Quirk_` como efeito colateral de outra tarefa.
- Em mudanças de desempenho, a saída deve continuar idêntica byte a byte; com um dump real, confira com `tools/compare-output.ps1`.
- Mantenha consistência com o código vizinho, seja objetivo e não especule regras ausentes: se faltar evidência no repositório, pergunte.
