# TextKit

<!-- mcp-name: io.github.usikpavel/textkit -->

**Text utilities for agents and people: line endings, BOM, encoding detection, mojibake check, markdown links and source fetch.**

[![nuget](https://img.shields.io/nuget/v/TextKit)](https://www.nuget.org/packages/TextKit)
![OS](https://img.shields.io/badge/OS-Windows%20%7C%20Linux-blue)
[![license](https://img.shields.io/badge/license-MIT-green)](https://github.com/usikpavel/textkit/blob/v0.1.0/LICENSE)
[![solo-dotnet-harness](https://img.shields.io/badge/solo--dotnet--harness-0.3.1-blueviolet)](https://github.com/usikpavel/solo-dotnet-harness)

**English** | [Русский](https://github.com/usikpavel/textkit/blob/v0.1.0/README.ru.md)

`textkit` is one .NET tool for the text problems that break a build or an agent's reading: mixed line
endings, a missing UTF-8 BOM in a PowerShell script, a file in CP1251 or Shift_JIS, mojibake in captured
console output, broken markdown links and a web page saved in the wrong encoding. It works as a CLI and
as an MCP server.

[![textkit commands](https://raw.githubusercontent.com/usikpavel/textkit/v0.1.0/assets/textkit.png)](https://raw.githubusercontent.com/usikpavel/textkit/v0.1.0/assets/textkit.png)

> **Status: 0.1.0.** Command names and MCP tool names may change before 1.0.

> **Used by [Solo .NET Harness](https://github.com/usikpavel/solo-dotnet-harness): the harness calls `textkit` through thin wrappers for its text tools.**

## What is TextKit?

TextKit is a set of small text operations that share one encoding library: BOM detection, strict UTF-8,
legacy code pages, language profiles and page charset detection.

Non-ASCII text breaks quietly. PowerShell 5.1 reads a UTF-8 script without BOM as ANSI and turns Cyrillic
into garbage. A build fails because one file has CRLF and another has LF. A captured console output shows
boxes instead of letters, and nobody notices until the agent repeats the corrupted text. A markdown link
breaks after a file was renamed or a space was encoded as `%20`. A fetched page is saved in the wrong
encoding and reads as mojibake.

TextKit makes each of these a single command with an exit code: check first, then fix. The same operations
are exposed as MCP tools, so an agent can call them without a terminal.

## Key Features

- **One binary for text hygiene.** `eol`, `bom`, `decode`, `suspect`, `md links` and `fetch` live in one
  tool with one encoding library, so the same encoding names and profiles work everywhere.
- **Check before write.** `eol --check` and `bom --check` change nothing and return exit code `1` when a
  file needs a fix; `md links check` reports broken links and `%20` in paths.
- **Mojibake detection.** `suspect` finds `U+FFFD`, CP866 box-drawing characters and characters outside
  the expected language profile; profiles cover Cyrillic, Japanese, Chinese, Korean, Arabic, Hebrew and
  Latin.
- **Pages saved as readable text.** `fetch` unwraps gzip/deflate, takes the charset from BOM, `meta` or a
  profile, converts HTML to plain text and says when the encoding was guessed.
- **Explicit paths, no hidden settings.** Every path and output directory is an argument; nothing is read
  from project files or environment variables.
- **MCP server in the same package.** `textkit mcp` gives an agent `text_eol`, `text_bom`, `text_decode`,
  `text_suspect`, `md_links` and `fetch_source` over stdio or HTTP.

## Examples

```bash
textkit eol src --check --eol lf            # what would change to LF, write nothing
textkit bom scripts --recurse --filter "*.ps1"
textkit decode captured.txt cp866 --out-dir .out
textkit suspect .out/stdout.txt --out-dir .out
textkit md links check --root . --exclude Temp
textkit fetch https://example.com/page --out-dir sources
```

A typical sequence: capture a command output, check it for mojibake, and decode it when the capture used
the wrong encoding:

```bash
textkit decode captured.txt cp866 --out-dir .out
textkit suspect .out/stdout.txt --out-dir .out
```

## When not to use it

- **You need a full text editor or converter.** TextKit does not transcode to arbitrary encodings (it
  decodes to UTF-8 and adds a BOM), does not reformat text and does not touch binary files.
- **You need a full markdown link checker.** `md links` checks relative links to `.md` files and `%20` in
  paths; it does not check anchors, images, external URLs or rewrite links to new targets.
- **You need a web scraper.** `fetch` downloads a page as text; it does not run JavaScript, keep cookies or
  bypass authentication.
- **Your platform is macOS.** CI covers Windows and Linux; macOS is not tested.

## Requirements

- .NET 10 SDK, or the .NET 10 runtime with the ASP.NET Core shared framework (the SDK includes both).
- Windows or Linux. `run` uses `cmd.exe` and is available on Windows only.
- `git` for `md links check --changed` (changed files against a base branch).

## Installation

### dnx (one-off)

```bash
dnx TextKit@0.1.0 --yes -- --version
```

No installation. The version is fixed in the command; `--` separates `dnx` options from tool arguments.

### Global tool

```bash
dotnet tool install -g TextKit
textkit --version
```

The command is available in any directory; update it with `dotnet tool update -g TextKit`.

### Local tool

```bash
dotnet new tool-manifest
dotnet tool install TextKit
dotnet tool run textkit --version
```

After a clone, restore with `dotnet tool restore`; the version is fixed in `.config/dotnet-tools.json`.

## MCP client

The MCP server is in the same package:

```bash
dnx TextKit@0.1.0 --yes -- mcp
```

An MCP client entry for stdio:

```json
{
  "mcpServers": {
    "textkit": { "command": "dnx", "args": ["TextKit@0.1.0", "--yes", "--", "mcp"] }
  }
}
```

With the global tool use `"command": "textkit", "args": ["mcp"]`. For streamable HTTP run
`textkit mcp --http` (default port `9184`) and point the client to `http://127.0.0.1:9184/mcp`.

## Commands

| Command | What it does |
|---|---|
| `eol <path>...` | Normalize line endings to `crlf` (default) or `lf`; binary files are skipped. |
| `bom <path>` | Convert text files to UTF-8 with BOM; `.cmd`/`.bat` are never touched. |
| `decode <file> [encoding] [output]` | Re-encode a file to UTF-8; detects the encoding unless given. |
| `suspect <file>` | Find lines with mojibake signs and write them to `suspect.txt`. |
| `run [--enc <name>] [--out-dir <dir>] <command>` | Run a command through `cmd.exe` and capture stdout/stderr to UTF-8 files (Windows only). |
| `md links check\|fix` | Find or fix broken relative `.md` links and `%20` in paths. |
| `fetch <url>...` | Download pages with the right encoding as UTF-8 text. |
| `mcp [--http] [--port <port>]` | MCP server over stdio (default) or streamable HTTP on loopback. |

| Option | Commands | Meaning |
|---|---|---|
| `--check` | `eol`, `bom` | Report only; write nothing; exit code `1` when a file needs a fix. |
| `--eol <crlf\|lf>` | `eol` | Target line ending (default `crlf`). |
| `--list` | `eol` | Print every changed file. |
| `--recurse`, `--filter <pattern>` | `bom` | Walk subdirectories and choose the file name pattern (default `*.ps1`). |
| `--out-dir <dir>` | `decode`, `suspect`, `run` | Directory for the default output file (default: current directory). |
| `--profile <file>` | `suspect` | Profile JSON with expected Unicode ranges (default `.console-utf8.json` in the current directory, otherwise Cyrillic). |
| `--root <dir>` | `md links` | Root to check (default: git root of the current directory, otherwise the current directory). |
| `--exclude <dir>` | `md links` | Directory to skip, relative to the root; repeatable. |
| `--changed <branch>` | `md links check` | Check only files changed against the branch. |
| `--out <file>`, `--out-dir <dir>` | `fetch` | Output file for one URL, or output directory (default: current directory). |
| `--charset <name>`, `--profile <name>` | `fetch` | Forced input encoding or language profile. |
| `--raw`, `--html`, `--timeout <sec>` | `fetch` | Save bytes after decompression, keep HTML markup, request timeout (default 60 s). |

## MCP tools

| Tool | What it does |
|---|---|
| `text_eol` | Normalize line endings in a file or directory; `check` only reports. |
| `text_bom` | Convert text files to UTF-8 with BOM; `check` only reports. |
| `text_decode` | Decode a file in an unknown encoding to a UTF-8 file and return its path. |
| `text_suspect` | Find mojibake lines and write `suspect.txt`; returns the suspect lines. |
| `md_links` | Check relative markdown links and `%20` in paths; `fix` decodes `%20`. |
| `fetch_source` | Download a page as UTF-8 text; returns the saved path and detected encoding. |

Tool arguments mirror the CLI options: paths and output directories are explicit call arguments, and the
result is JSON. `run` is not exposed over MCP.

## Agent skill

`skills/textkit/SKILL.md` describes when to use each command, how to choose between `eol` and `bom`,
`decode` and `suspect`, typical sequences and limits. Copy it into the skills directory of your agent, for
example `.claude/skills/textkit/SKILL.md` or `.comate/skills/textkit/SKILL.md`. The same file is inside the
NuGet package at `skills/textkit/SKILL.md`.

## Build and test

```bash
dotnet build TextKit.slnx -c Release
dotnet run --project tests/TextKit.Tests/TextKit.Tests.csproj -c Release -- --no-ansi --progress off
dotnet pack src/TextKit/TextKit.csproj -c Release -o nupkg
```

The test project uses TUnit (`Microsoft Testing Platform`). The package contains
`tools/net10.0/any/textkit.dll`, `.mcp/server.json`, `skills/textkit/SKILL.md`, `README.md`,
`README.ru.md`, `LICENSE`, `CHANGELOG.md` and `THIRD-PARTY-NOTICES.md`.

## Update and uninstall

```bash
dotnet tool update -g TextKit
dotnet tool uninstall -g TextKit
```

## License

MIT. See [LICENSE](https://github.com/usikpavel/textkit/blob/v0.1.0/LICENSE) and
[THIRD-PARTY-NOTICES.md](https://github.com/usikpavel/textkit/blob/v0.1.0/THIRD-PARTY-NOTICES.md).
