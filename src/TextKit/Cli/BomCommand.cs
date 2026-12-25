using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TextKit.Features.Conversion;
using TextKit.Features.Conversion.Cli;

namespace TextKit.Cli;

/// <summary>bom: перевод файлов в UTF-8 с BOM.</summary>
internal static class BomCommand
{
    public static Command Build(IServiceProvider services, ILogger logger)
    {
        var pathArgument = new Argument<string?>("path")
        {
            Description = "File or directory.",
            Arity = ArgumentArity.ZeroOrOne,
        };
        var checkOption = new Option<bool>("--check", "-Check")
        {
            Description = "Check only: write nothing; exit 1 if any file needs conversion.",
        };
        var recurseOption = new Option<bool>("--recurse", "-Recurse")
        {
            Description = "Walk subdirectories.",
        };
        var filterOption = new Option<string>("--filter", "-Filter")
        {
            Description = "File name pattern for directory mode.",
            DefaultValueFactory = _ => "*.ps1",
        };

        var command = new Command("bom", "convert files to UTF-8 with BOM");
        command.Arguments.Add(pathArgument);
        command.Options.Add(checkOption);
        command.Options.Add(recurseOption);
        command.Options.Add(filterOption);
        LogOptions.Add(command);
        command.SetAction(parse =>
        {
            var path = parse.GetValue(pathArgument);
            if (string.IsNullOrEmpty(path))
            {
                logger.LogError("Path is required: pass a file or directory (see --help).");
                return 1;
            }

            var request = new ConversionRequest(
                path,
                parse.GetValue(filterOption) ?? "*.ps1",
                parse.GetValue(recurseOption),
                parse.GetValue(checkOption));
            return ConvertCommand.Run(request, services.GetRequiredService<BomConverter>(), logger);
        });
        return command;
    }
}
