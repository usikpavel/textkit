using System.CommandLine;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TextKit.Cli;
using TextKit.Common;
using TextKit.Features.Capture;
using TextKit.Features.Capture.Cli;
using TextKit.Features.Mcp;
using TextKit.Features.Suspect.Cli;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
// stdio MCP owns stdout: no console redirection for the `mcp` command.
if (args.Length == 0 || args[0] != "mcp")
    ConsoleOutput.Utf8();

if (args.Length > 0 && args[0] == "run" && !OperatingSystem.IsWindows())
{
    Console.WriteLine("error: run is available on Windows only");
    return 1;
}

// `decode`, `suspect` и `run` — готовые команды со своим разбором аргументов;
// `run` принимает чужую командную строку, её нельзя отдавать System.CommandLine.
if (args.Length > 0 && args[0] is "decode" or "suspect" or "run")
{
    try
    {
        return args[0] switch
        {
            "decode" => DecodeCommand.Run(args[1..]),
            "suspect" => SuspectCommand.Run(args[1..]),
            _ => RunCommand.Execute(args[1..]),
        };
    }
    catch (Exception exception)
    {
        // Текст ошибки может содержать кириллицу — кладём его файлом, в консоль печатаем только ASCII.
        var path = OutputWriter.WriteText(OutputPaths.Stderr(OutputPaths.Resolve(null)), exception.ToString());
        Console.WriteLine($"error: {exception.GetType().Name} see {path}");
        return 2;
    }
}

var logPath = Argument("--log", args);
var logLevel = Argument("--log-level", args);

var services = new ServiceCollection();
services.AddLogging(builder =>
{
    builder.AddSimpleConsole(options => options.SingleLine = true);
    if (logPath is not null)
        builder.AddProvider(new FileLoggerProvider(logPath));
    builder.SetMinimumLevel(ParseLogLevel(logLevel));
});
services.AddTextKitFeatures();

using var provider = services.BuildServiceProvider();
var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("textkit");

var root = new RootCommand("textkit — text utilities: eol, bom, decode, suspect, run, md, fetch, mcp");
root.Subcommands.Add(EolCommand.Build(provider, logger));
root.Subcommands.Add(BomCommand.Build(provider, logger));
root.Subcommands.Add(new Command("decode", "re-encode a file to UTF-8"));
root.Subcommands.Add(new Command("suspect", "find lines with broken text encoding"));
root.Subcommands.Add(new Command("run", "run a command and capture output to UTF-8 files (Windows only)"));
root.Subcommands.Add(MdCommand.Build(provider));
root.Subcommands.Add(FetchCli.Build());
root.Subcommands.Add(McpCli.Build());

var invocation = new InvocationConfiguration { EnableDefaultExceptionHandler = false };
try
{
    return await root.Parse(args).InvokeAsync(invocation, CancellationToken.None);
}
catch (Exception exception)
{
    logger.LogError(exception, "Failure.");
    return 1;
}

static LogLevel ParseLogLevel(string? value)
    => Enum.TryParse<LogLevel>(value, ignoreCase: true, out var level) ? level : LogLevel.Information;

static string? Argument(string name, string[] arguments)
{
    for (var i = 0; i < arguments.Length; i++)
    {
        if (arguments[i] == name && i + 1 < arguments.Length)
            return arguments[i + 1];
        if (arguments[i].StartsWith(name + "=", StringComparison.Ordinal))
            return arguments[i][(name.Length + 1)..];
    }

    return null;
}
