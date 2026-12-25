using System.CommandLine;
using TextKit.Features.Fetch;

namespace TextKit.Cli;

/// <summary>fetch: download sources with correct encoding.</summary>
internal static class FetchCli
{
    public static Command Build()
    {
        var urlsArgument = new Argument<string[]>("url")
        {
            Description = "Source URL (one or more).",
            Arity = ArgumentArity.OneOrMore,
        };
        var outOption = new Option<string?>("--out", "-o")
        {
            Description = "Output file for one URL.",
        };
        var outDirOption = new Option<string?>("--out-dir")
        {
            Description = "Output directory (default: current directory).",
        };
        var charsetOption = new Option<string?>("--charset") { Description = "Forced input encoding." };
        var profileOption = new Option<string?>("--profile")
        {
            Description = "Forced language profile: cyrillic, japanese, chinese, korean, arabic, hebrew, latin.",
        };
        var rawOption = new Option<bool>("--raw") { Description = "Save raw bytes (after decompression, no decoding)." };
        var htmlOption = new Option<bool>("--html") { Description = "Keep HTML markup instead of converting to text." };
        var timeoutOption = new Option<int>("--timeout")
        {
            Description = "Request timeout in seconds (default: 60).",
            DefaultValueFactory = _ => 60,
        };

        var command = new Command("fetch", "download sources with correct encoding");
        command.Arguments.Add(urlsArgument);
        command.Options.Add(outOption);
        command.Options.Add(outDirOption);
        command.Options.Add(charsetOption);
        command.Options.Add(profileOption);
        command.Options.Add(rawOption);
        command.Options.Add(htmlOption);
        command.Options.Add(timeoutOption);
        command.SetAction(parse => FetchCommand.Execute(
            parse.GetValue(urlsArgument) ?? [],
            parse.GetValue(outOption),
            parse.GetValue(outDirOption),
            parse.GetValue(charsetOption),
            parse.GetValue(profileOption),
            parse.GetValue(rawOption),
            parse.GetValue(htmlOption),
            parse.GetValue(timeoutOption)));
        return command;
    }
}
