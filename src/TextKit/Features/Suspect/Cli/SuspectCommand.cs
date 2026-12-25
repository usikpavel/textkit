using System.CommandLine;

namespace TextKit.Features.Suspect.Cli;

/// <summary>
/// suspect: find lines with mojibake signs and write them to `suspect.txt` in the output directory.
/// Profile: `.console-utf8.json` in the current directory by default or `--profile <file>`; absent — Cyrillic.
/// Exit code: 0 — no suspects, 1 — suspects or unexpected encoding.
/// </summary>
public static class SuspectCommand
{
    public static int Run(string[] args)
    {
        var fileArgument = new Argument<string>("file") { Description = "File to check (usually stdout.txt)." };
        var profileOption = new Option<string?>("--profile")
        {
            Description = "Profile JSON file (default: .console-utf8.json in current directory).",
        };
        var outDirOption = new Option<string?>("--out-dir")
        {
            Description = "Output directory for suspect.txt (default: current directory).",
        };

        var root = new RootCommand("suspect — find lines with broken text encoding");
        root.Arguments.Add(fileArgument);
        root.Options.Add(profileOption);
        root.Options.Add(outDirOption);
        root.SetAction(parse =>
        {
            var result = SuspectService.Check(
                parse.GetValue(fileArgument)!,
                parse.GetValue(profileOption),
                parse.GetValue(outDirOption));
            Console.WriteLine(
                $"suspect: profile={result.Profile} enc={result.Encoding} in={result.Input} lines={result.Lines} suspects={result.Suspects.Count} out={result.Output}");
            return result.Suspects.Count > 0 ? 1 : 0;
        });

        var invocation = new InvocationConfiguration { EnableDefaultExceptionHandler = false };
        return root.Parse(args).Invoke(invocation);
    }
}
