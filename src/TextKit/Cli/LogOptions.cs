using System.CommandLine;

namespace TextKit.Cli;

/// <summary>Общие ключи логирования в файл: обрабатываются при старте, парсеру нужны только для приёма.</summary>
internal static class LogOptions
{
    public static void Add(Command command)
    {
        command.Options.Add(new Option<string?>("--log")
        {
            Description = "Write log to a file (UTF-8). Read at start; accepted here so the parser knows the option.",
        });
        command.Options.Add(new Option<string?>("--log-level")
        {
            Description = "Log level: Trace, Debug, Information, Warning, Error.",
        });
    }
}
