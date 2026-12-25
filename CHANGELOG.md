# Changelog

## 0.1.1 - 2026-12-25

- `md links check|fix`: links and `%20` inside fenced code blocks (``` and ~~~, with or without a language)
  are ignored; a fence closes only with the same character and at least the same length, and an unclosed
  fence hides the rest of the file.

## 0.1.0 - 2026-12-25

- First public release: one .NET tool for text and documentation utilities: `eol`, `bom`, `decode`,
  `suspect`, `run` (Windows only), `md links`, `fetch` and `mcp`.
- Shared encoding library: BOM, strict UTF-8, CP1251/UTF-16/UTF-32 detection, language profiles and
  page charset detection (UTF.Unknown), superset normalization (`gb18030` -> `gbk`, `ks_c_5601-1987` ->
  `euc-kr`).
- English CLI messages and `--help`; paths and settings are explicit arguments, no harness files or
  environment variables are read.
- `md links check|fix`: `--root` defaults to the git root or the current directory; repeatable
  `--exclude <dir>`; `--changed <branch>` checks only changed files.
- `fetch`: `--out <file>` for one URL, `--out-dir <dir>` for one or more; without them the file goes to
  the current directory and the report prints the full path.
- `decode` and `suspect`: `--out-dir`; `suspect --profile <file>`.
- MCP server `textkit mcp` (stdio by default, `--http` for streamable HTTP on port 9184) with
  `text_eol`, `text_bom`, `text_decode`, `text_suspect`, `md_links` and `fetch_source`.
- Agent skill `skills/textkit/SKILL.md` in the repository and in the NuGet package.
- `run` uses `cmd.exe` and is available on Windows only; the other commands work on Windows and Linux.
