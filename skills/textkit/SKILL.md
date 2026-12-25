---
name: textkit
description: >-
  Text and documentation hygiene with the TextKit CLI and MCP tools: fix line endings, add a UTF-8 BOM,
  decode a file in an unknown encoding, find mojibake, check or fix markdown links, and download a web
  page with the right encoding. Use when text looks corrupted, a build complains about line endings or
  encoding, a .ps1 file shows broken Cyrillic, markdown links are broken, or a source page must be saved
  as UTF-8 text.
---

# TextKit

TextKit is one command (`textkit`) and one MCP server (`textkit mcp`). CLI commands and MCP tools do the
same work; use the CLI in a terminal and the MCP tools from an agent.

## Choosing a command

| Need | CLI | MCP tool |
|---|---|---|
| Line endings CRLF/LF | `textkit eol <path>` | `text_eol` |
| UTF-8 with BOM (PowerShell 5.1 scripts) | `textkit bom <path>` | `text_bom` |
| Read a file in a legacy encoding | `textkit decode <file>` | `text_decode` |
| Find broken text in captured output | `textkit suspect <file>` | `text_suspect` |
| Check or fix markdown links | `textkit md links check\|fix` | `md_links` |
| Download a page as UTF-8 text | `textkit fetch <url>` | `fetch_source` |

## eol or bom?

- `eol` changes only line endings (bytes CR/LF); the encoding and BOM stay as they are. Binary files are
  skipped. Use `--check` to see what would change; exit code `1` means a file differs.
- `bom` converts a text file to UTF-8 with BOM; it detects UTF-8, UTF-16, UTF-32 and CP1251. `.cmd` and
  `.bat` files are never touched (BOM breaks the first line). Use `--check` to only report.
- Sequence for a Windows PowerShell 5.1 script with Cyrillic: `textkit bom script.ps1`, then
  `textkit eol script.ps1 --eol crlf`.

## decode or suspect?

- `decode` reads a file in an unknown encoding and writes a UTF-8 copy. The encoding is detected; pass it
  explicitly (`utf8`, `utf8bom`, `cp1251`, `cp866`, `cp936`, `utf16`, `utf16be`) when detection is wrong.
  The output is `stdout.txt` in `--out-dir` (default: current directory) or the given file.
- `suspect` checks an already UTF-8 file for mojibake signs: `U+FFFD`, CP866 box-drawing characters,
  and characters outside the expected profile (Cyrillic by default). Suspect lines go to `suspect.txt`;
  exit code `1` means there are suspects.
- Sequence: capture a command output, then check it: `textkit suspect stdout.txt --out-dir <dir>`.
  If the capture was decoded with the wrong encoding, `textkit decode` it with the right one.

## md links

- `textkit md links check [--root <dir>] [--exclude <dir>]... [--changed <branch>]` finds links to `.md`
  files that do not resolve and `%20` in paths. Exit code `1` means findings.
- `textkit md links fix [--root <dir>] [--exclude <dir>]...` decodes `%20` in path words; real URLs are
  not touched.
- The root defaults to the git root of the current directory, otherwise the current directory. Excluded
  directories are relative to the root and can be repeated.
- Fenced code blocks (``` or ~~~, with or without a language) are skipped; links and `%20` in inline code
  are still checked.

## fetch

- `textkit fetch <url>` downloads the page, unwraps gzip/deflate, detects the encoding from BOM,
  `meta charset` or a language profile (`--profile cyrillic|japanese|chinese|korean|arabic|hebrew|latin`),
  and writes UTF-8 text. HTML becomes plain text unless `--html` is given; `--raw` saves the bytes after
  decompression.
- Without `--out` or `--out-dir` the file is written to the current directory; the report prints the full
  path. `--out <file>` is for one URL, `--out-dir <dir>` for one or more.
- The report marks a guessed encoding with `[!] encoding guessed`; pass `--charset` when you know it.

## MCP

`textkit mcp` starts a stdio MCP server with `text_eol`, `text_bom`, `text_decode`, `text_suspect`,
`md_links` and `fetch_source`; `textkit mcp --http --port 9184` serves streamable HTTP at
`http://127.0.0.1:9184/mcp`. Tool arguments mirror the CLI options: paths and output directories are
explicit arguments. Tools return JSON: findings, changed files, saved paths and detected encodings.

## Limits

- `textkit run` (command capture through `cmd.exe`) is Windows-only and not part of the MCP server.
- `decode` and `suspect` work with single files, not directories.
- `fetch` needs network access; the page must be reachable without authentication.
- `md links fix` only decodes `%20` in paths; it does not rewrite links to new targets.
