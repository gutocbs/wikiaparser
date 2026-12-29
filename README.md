# Genshin Wiki Parser

> Extracts structured JSON from a Genshin Impact Fandom database dump.

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet\&logoColor=white)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-29ab87.svg)](#license)

[![Release](https://img.shields.io/github/v/release/gutocbs/wikiaparser)](https://github.com/gutocbs/wikiaparser/releases)

---

## Table of contents

* [Overview](#overview)
* [What it parses](#what-it-parses)
* [Quick start](#quick-start)
* [Command-line options](#command-line-options)
* [Output](#output)
* [Configuration](#configuration)
* [Build, test & publish](#build-test--publish)
* [Project layout](#project-layout)
* [License](#license)
* [Legal](#legal)

---

## Overview

This console app streams a MediaWiki XML dump, detects the type of each page from its wikitext, parses it into a typed DTO and writes one set of JSON files per type.

All types are exported at the end of the run. Character pages are spread over several subpages, so a character is only complete after the whole dump has been read.

---

## What it parses

The type is chosen by the infobox template. Spaces and underscores in the template name are equivalent.

| Type | File prefix | Page marker |
| --- | --- | --- |
| Playable characters | `playableCharacters` | `{{Character Infobox` with character tabs, no `/` in the title and a `type` other than NPC |
| NPCs, with dialogue | `npcs` | `{{Character Infobox` with an NPC `type`, or none |
| Quests, with dialogue | `quest` | `{{Quest Infobox` |
| Weapons | `weapons` | `{{Weapon Infobox` |
| Artifact pieces | `artifacts` | `{{Artifact Infobox` |
| Enemies | `enemy` | `{{Enemy Infobox` |
| Factions | `factions` | `{{Faction Infobox` |
| Book collections | `books` | `{{Book Collection Infobox` |
| Locations | `location` | `{{Location Infobox` |
| Items | `item` | `{{Item Infobox` |
| Furnishings | `furnishing` | `{{Furnishing Infobox` |

Playable characters also receive data from other pages: `/Profile` or `/Lore`, `/Storyline`, `/Voice-Overs`, `/Companion` and their namecard.

---

## Quick start

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. Download the database dump from the wiki's `Special:Statistics` page and extract the `.xml` file.
3. Run from the repository root:

```bash
dotnet run -c Release --project "Genshin Wiki Parser/Genshin Wiki Parser.csproj" -- --input "/path/to/gensinimpact_pages_full.xml" --out "./out"
```

Use an absolute path in `--input`: a relative one is resolved from the folder of the executable, not from the current folder.

---

## Command-line options

| Option | Default | Description |
| --- | --- | --- |
| `--input <path>` | `gensinimpact_pages*.xml` | Dump to read. The file name may contain `*`, but exactly one file must match. |
| `--out <folder>` | `files` | Output folder. A relative path is resolved from the current folder. |
| `--reader-queue <n>` | `8` | Batches of pages the reader thread may read ahead. `0` turns the thread off. The output is the same. |
| `--reader-batch <n>` | `64` | Pages per batch, 1 or more. |

An unknown option, a missing or invalid value, or a missing input file prints an error and ends with exit code 1.

---

## Output

```text
out/
  playableCharacters_01.txt
  playableCharacters_02.txt
  npcs_01.txt
  weapons_01.txt
  ...
```

* Each file is a valid JSON array, saved as `<prefix>_NN.txt`.
* A new file starts when the current one reaches 500,000 words or 200 MB.
* `ObjectType` is written as a number. Fields without a value are omitted, but empty texts and lists are kept.
* Sections that the wiki has not written yet, such as `(To be added.)`, are omitted.
* Player choices in quest and NPC dialogue have `[Choice]` as the speaker.

**Files from previous runs.** Files with the same name are overwritten. After a successful export, the parser also deletes the leftover parts of each exported type. For example, if the new run ends at `quest_13.txt`, an old `quest_14.txt` is deleted and listed in the console. Other files are never deleted, and a type with no items in the new run keeps its old files.

At the end, the console shows how many items of each type were exported. A type, or a character part, with zero items produces a warning, because the wiki format may have changed.

---

## Configuration

The files are copied next to the executable. Command-line options override `runtime-settings.json`.

| File | Contents |
| --- | --- |
| `Configuration/runtime-settings.json` | Default input, output folder, ignore list path and reader settings |
| `Configuration/export-settings.json` | File extension, size limits and JSON formatting |
| `Configuration/parser-registrations.json` | Exported types (`objectType`) and their file prefixes (`key`) |
| `IgnoreList.json` | Pages to skip |

In `IgnoreList.json`, matching ignores case:

* `titles`: an entry that ends with `:`, such as `File:`, matches only the start of the title. Any other entry matches any part of it.
* `keywords`: matches any part of the title or of the page text.

---

## Build, test & publish

```bash
dotnet build "Genshin Wiki Parser.sln"
dotnet test "Genshin Wiki Parser.sln"

# Windows x64
dotnet publish "Genshin Wiki Parser/Genshin Wiki Parser.csproj" -c Release -r win-x64 -o out/win-x64

# Linux x64
dotnet publish "Genshin Wiki Parser/Genshin Wiki Parser.csproj" -c Release -r linux-x64 -o out/linux-x64
```

To compare the output of two versions, use `tools/compare-output.ps1`.

---

## Project layout

| Path | Contents |
| --- | --- |
| `Genshin Wiki Parser/Parsers/` | One parser per type |
| `Genshin Wiki Parser/Services/` | Dump reader, page handling and export |
| `Genshin Wiki Parser/Models/` | DTOs written to the JSON files |
| `Genshin Wiki Parser/Helpers/` | Wikitext cleanup, command line, ignore list and console summary |
| `Genshin Wiki Parser.Tests/` | Tests, a small synthetic dump and output snapshots |
| `tools/` | Output comparison script |

[AGENTS.md](AGENTS.md) describes the architecture and conventions, in Portuguese.

---

## License

[MIT](LICENSE)

---

## Legal

Genshin Impact and related content © COGNOSPHERE/HoYoverse.

Data extracted here is for educational and research purposes.
