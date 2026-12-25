using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TextKit.Features.LineEndings;
using TextKit.Features.LineEndings.Cli;

namespace TextKit.Cli;

/// <summary>eol: приведение переводов строк к одному виду.</summary>
internal static class EolCommand
{
    public static Command Build(IServiceProvider services, ILogger logger)
    {
        var pathsArgument = new Argument<string[]>("path")
        {
            Description = "Files and directories (one or more).",
            Arity = ArgumentArity.ZeroOrMore,
        };
        var eolOption = new Option<string>("--eol", "-Eol")
        {
            Description = "Target line ending: crlf (default) or lf.",
            DefaultValueFactory = _ => "crlf",
        };
        var listOption = new Option<bool>("--list", "-List")
        {
            Description = "Print the path of every changed file.",
        };
        var checkOption = new Option<bool>("--check")
        {
            Description = "Check only: exit 1 if any file has a different line ending.",
        };

        var command = new Command("eol", "normalize line endings");
        command.Arguments.Add(pathsArgument);
        command.Options.Add(eolOption);
        command.Options.Add(listOption);
        command.Options.Add(checkOption);
        LogOptions.Add(command);
        command.SetAction(parse =>
        {
            var paths = parse.GetValue(pathsArgument) ?? [];
            if (paths.Length == 0)
            {
                logger.LogError("Path is required: pass a file or directory (see --help).");
                return 1;
            }

            var target = LineEndingKindExtensions.Parse(parse.GetValue(eolOption));
            return ConvertCommand.Run(
                paths,
                target,
                parse.GetValue(listOption),
                parse.GetValue(checkOption),
                services.GetRequiredService<LineEndingNormalizer>(),
                logger);
        });
        return command;
    }
}
