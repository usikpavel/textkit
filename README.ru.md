# TextKit

<!-- mcp-name: io.github.usikpavel/textkit -->

**Текстовые утилиты для агентов и людей: переводы строк, BOM, определение кодировки, поиск порчи текста, ссылки markdown и загрузка страниц.**

[![nuget](https://img.shields.io/nuget/v/TextKit)](https://www.nuget.org/packages/TextKit)
![OS](https://img.shields.io/badge/OS-Windows%20%7C%20Linux-blue)
[![license](https://img.shields.io/badge/license-MIT-green)](https://github.com/usikpavel/textkit/blob/v0.1.0/LICENSE)
[![solo-dotnet-harness](https://img.shields.io/badge/solo--dotnet--harness-0.3.1-blueviolet)](https://github.com/usikpavel/solo-dotnet-harness)

[English](https://github.com/usikpavel/textkit/blob/v0.1.0/README.md) | **Русский**

`textkit` — один .NET-инструмент для текстовых проблем, которые ломают сборку или чтение агентом:
смешанные переводы строк, отсутствующий UTF-8 BOM в скрипте PowerShell, файл в CP1251 или Shift_JIS,
порча текста в захваченном выводе консоли, битые ссылки markdown и страница, сохранённая не в той
кодировке. Работает как CLI и как MCP-сервер.

[![команды textkit](https://raw.githubusercontent.com/usikpavel/textkit/v0.1.0/assets/textkit.png)](https://raw.githubusercontent.com/usikpavel/textkit/v0.1.0/assets/textkit.png)

> **Статус: 0.1.0.** Имена команд и MCP-инструментов могут измениться до 1.0.

> **Используется в [Solo .NET Harness](https://github.com/usikpavel/solo-dotnet-harness): харнесс вызывает `textkit` через тонкие обёртки для своих текстовых инструментов.**

## Что такое TextKit?

TextKit — набор небольших текстовых операций с общей библиотекой кодировок: определение BOM, строгий
UTF-8, старые кодовые страницы, языковые профили и определение кодировки страницы.

Не-ASCII текст ломается тихо. PowerShell 5.1 читает UTF-8-скрипт без BOM как ANSI и превращает кириллицу
в мусор. Сборка падает, потому что в одном файле CRLF, а в другом LF. В захваченном выводе консоли
вместо букв квадраты, и никто этого не замечает, пока агент не повторит испорченный текст. Ссылка
markdown ломается после переименования файла или кодирования пробела как `%20`. Загруженная страница
сохраняется не в той кодировке и читается как кракозябры.

TextKit делает каждую из этих задач одной командой с кодом возврата: сначала проверка, потом правка.
Те же операции доступны как MCP-инструменты, поэтому агент может вызвать их без терминала.

## Ключевые возможности

- **Один бинарник для текстовой гигиены.** `eol`, `bom`, `decode`, `suspect`, `md links` и `fetch`
  живут в одном инструменте с одной библиотекой кодировок: имена кодировок и профили работают везде
  одинаково.
- **Сначала проверка, потом запись.** `eol --check` и `bom --check` ничего не меняют и возвращают код
  `1`, когда файлу нужна правка; `md links check` показывает битые ссылки и `%20` в путях.
- **Поиск порчи текста.** `suspect` находит `U+FFFD`, символы рисования рамок CP866 и символы вне
  ожидаемого языкового профиля; профили есть для кириллицы, японского, китайского, корейского,
  арабского, иврита и латиницы.
- **Страницы сохраняются читаемым текстом.** `fetch` распаковывает gzip/deflate, берёт кодировку из
  BOM, `meta` или профиля, превращает HTML в обычный текст и говорит, когда кодировка подобрана.
- **Явные пути, никаких скрытых настроек.** Каждый путь и каталог результата — аргумент; ничего не
  читается из файлов проекта или переменных окружения.
- **MCP-сервер в том же пакете.** `textkit mcp` даёт агенту `text_eol`, `text_bom`, `text_decode`,
  `text_suspect`, `md_links` и `fetch_source` по stdio или HTTP.

## Примеры

```bash
textkit eol src --check --eol lf            # что изменится на LF, ничего не записывать
textkit bom scripts --recurse --filter "*.ps1"
textkit decode captured.txt cp866 --out-dir .out
textkit suspect .out/stdout.txt --out-dir .out
textkit md links check --root . --exclude Temp
textkit fetch https://example.com/page --out-dir sources
```

Типичная последовательность: захватить вывод команды, проверить его на порчу текста и декодировать,
если захват шёл не в той кодировке:

```bash
textkit decode captured.txt cp866 --out-dir .out
textkit suspect .out/stdout.txt --out-dir .out
```

## Когда не подходит

- **Нужен полноценный текстовый редактор или конвертер.** TextKit не перекодирует в произвольные
  кодировки (он декодирует в UTF-8 и добавляет BOM), не переформатирует текст и не трогает бинарные
  файлы.
- **Нужен полноценный проверщик ссылок markdown.** `md links` проверяет относительные ссылки на `.md` и
  `%20` в путях; он не проверяет якоря, картинки, внешние URL и не переписывает ссылки на новые цели.
- **Нужен веб-скрапер.** `fetch` загружает страницу как текст; он не выполняет JavaScript, не хранит
  cookie и не обходит авторизацию.
- **Ваша платформа — macOS.** CI покрывает Windows и Linux; macOS не проверяется.

## Требования

- .NET 10 SDK или .NET 10 runtime с общей платформой ASP.NET Core (в SDK есть и то и другое).
- Windows или Linux. `run` использует `cmd.exe` и доступен только в Windows.
- `git` для `md links check --changed` (изменённые файлы относительно базовой ветки).

## Установка

### dnx (разово)

```bash
dnx TextKit@0.1.0 --yes -- --version
```

Установка не нужна. Версия фиксируется в команде; `--` отделяет опции `dnx` от аргументов инструмента.

### Глобальный тул

```bash
dotnet tool install -g TextKit
textkit --version
```

Команда доступна в любом каталоге; обновление — `dotnet tool update -g TextKit`.

### Локальный тул

```bash
dotnet new tool-manifest
dotnet tool install TextKit
dotnet tool run textkit --version
```

После клона восстановление — `dotnet tool restore`; версия фиксируется в `.config/dotnet-tools.json`.

## MCP-клиент

MCP-сервер в том же пакете:

```bash
dnx TextKit@0.1.0 --yes -- mcp
```

Запись для MCP-клиента со stdio:

```json
{
  "mcpServers": {
    "textkit": { "command": "dnx", "args": ["TextKit@0.1.0", "--yes", "--", "mcp"] }
  }
}
```

С глобальным тулом используйте `"command": "textkit", "args": ["mcp"]`. Для streamable HTTP запустите
`textkit mcp --http` (порт по умолчанию `9184`) и укажите клиенту `http://127.0.0.1:9184/mcp`.

## Команды

| Команда | Что делает |
|---|---|
| `eol <path>...` | Приводит переводы строк к `crlf` (по умолчанию) или `lf`; бинарные файлы пропускаются. |
| `bom <path>` | Переводит текстовые файлы в UTF-8 с BOM; `.cmd`/`.bat` не трогает никогда. |
| `decode <file> [encoding] [output]` | Перекодирует файл в UTF-8; кодировка определяется, если не задана. |
| `suspect <file>` | Находит строки с признаками порчи текста и пишет их в `suspect.txt`. |
| `run [--enc <name>] [--out-dir <dir>] <command>` | Запускает команду через `cmd.exe` и пишет stdout/stderr в UTF-8-файлы (только Windows). |
| `md links check\|fix` | Находит или чинит битые относительные ссылки на `.md` и `%20` в путях. |
| `fetch <url>...` | Загружает страницы с правильной кодировкой как UTF-8 текст. |
| `mcp [--http] [--port <port>]` | MCP-сервер по stdio (по умолчанию) или streamable HTTP на loopback. |

| Опция | Команды | Значение |
|---|---|---|
| `--check` | `eol`, `bom` | Только проверить; ничего не писать; код `1`, когда файлу нужна правка. |
| `--eol <crlf\|lf>` | `eol` | Целевой перевод строк (по умолчанию `crlf`). |
| `--list` | `eol` | Печатать каждый изменённый файл. |
| `--recurse`, `--filter <pattern>` | `bom` | Обходить подкаталоги и выбрать шаблон имён файлов (по умолчанию `*.ps1`). |
| `--out-dir <dir>` | `decode`, `suspect`, `run` | Каталог файла результата по умолчанию (по умолчанию текущий каталог). |
| `--profile <file>` | `suspect` | JSON-профиль с ожидаемыми диапазонами Unicode (по умолчанию `.console-utf8.json` в текущем каталоге, иначе кириллица). |
| `--root <dir>` | `md links` | Корень проверки (по умолчанию корень git от текущего каталога, иначе текущий каталог). |
| `--exclude <dir>` | `md links` | Каталог, который не проверяется, относительно корня; можно повторять. |
| `--changed <branch>` | `md links check` | Проверять только файлы, изменённые относительно ветки. |
| `--out <file>`, `--out-dir <dir>` | `fetch` | Файл результата для одного URL или каталог результата (по умолчанию текущий каталог). |
| `--charset <name>`, `--profile <name>` | `fetch` | Принудительная входная кодировка или языковой профиль. |
| `--raw`, `--html`, `--timeout <sec>` | `fetch` | Сохранить байты после распаковки, оставить HTML-разметку, таймаут запроса (по умолчанию 60 с). |

## MCP-инструменты

| Инструмент | Что делает |
|---|---|
| `text_eol` | Приводит переводы строк в файле или каталоге; `check` только сообщает. |
| `text_bom` | Переводит текстовые файлы в UTF-8 с BOM; `check` только сообщает. |
| `text_decode` | Декодирует файл неизвестной кодировки в UTF-8 и возвращает путь. |
| `text_suspect` | Находит строки с порчей текста и пишет `suspect.txt`; возвращает найденные строки. |
| `md_links` | Проверяет относительные ссылки markdown и `%20` в путях; `fix` раскодирует `%20`. |
| `fetch_source` | Загружает страницу как UTF-8 текст; возвращает путь файла и определённую кодировку. |

Аргументы инструментов повторяют опции CLI: пути и каталоги результата — явные аргументы вызова,
результат — JSON. `run` по MCP не выставляется.

## Skill для агента

`skills/textkit/SKILL.md` описывает, когда применять каждую команду, как выбрать между `eol` и `bom`,
`decode` и `suspect`, типичные последовательности и ограничения. Скопируйте файл в каталог skills
своего агента, например `.claude/skills/textkit/SKILL.md` или `.comate/skills/textkit/SKILL.md`. Тот же
файл лежит внутри пакета NuGet по пути `skills/textkit/SKILL.md`.

## Сборка и тесты

```bash
dotnet build TextKit.slnx -c Release
dotnet run --project tests/TextKit.Tests/TextKit.Tests.csproj -c Release -- --no-ansi --progress off
dotnet pack src/TextKit/TextKit.csproj -c Release -o nupkg
```

Тестовый проект использует TUnit (`Microsoft Testing Platform`). В пакете лежат
`tools/net10.0/any/textkit.dll`, `.mcp/server.json`, `skills/textkit/SKILL.md`, `README.md`,
`README.ru.md`, `LICENSE`, `CHANGELOG.md` и `THIRD-PARTY-NOTICES.md`.

## Обновление и удаление

```bash
dotnet tool update -g TextKit
dotnet tool uninstall -g TextKit
```

## Лицензия

MIT. См. [LICENSE](https://github.com/usikpavel/textkit/blob/v0.1.0/LICENSE) и
[THIRD-PARTY-NOTICES.md](https://github.com/usikpavel/textkit/blob/v0.1.0/THIRD-PARTY-NOTICES.md).
