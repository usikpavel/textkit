# Contributing

Thanks for taking the time to contribute.

## Scope

- This repository is the TextKit command-line tool, MCP server and agent skill for text utilities:
  line endings, BOM, encodings, markdown links and source fetch.
- Keep one change per pull request; describe the behavior and the test that proves it.
- Add or update tests for behavior changes. A bug fix comes with a test that fails before it.
- Do not include private paths, tokens, or fetched pages that are not public fixtures.
- Update `CHANGELOG.md` for user-visible changes.

## Development

Requirements: .NET 10 SDK and `git`.

```bash
dotnet build TextKit.slnx -c Release
dotnet run --project tests/TextKit.Tests/TextKit.Tests.csproj -c Release -- --no-ansi --progress off
dotnet pack src/TextKit/TextKit.csproj -c Release -o nupkg
```

If your machine defines the `PLATFORM` environment variable, clear it before building.

## Pull requests

- Keep changes focused; do not mix refactoring with behavior changes.
- Explain why the change is needed and how it was verified.
- Public text is English; `README.ru.md` is the Russian translation.

## License

By contributing, you agree that your contributions are licensed under the MIT License.
