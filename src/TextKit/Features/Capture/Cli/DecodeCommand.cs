using System.CommandLine;

namespace TextKit.Features.Capture.Cli;

/// <summary>decode: re-encode a file to UTF-8 so it can be read directly.</summary>
public static class DecodeCommand
{
    public static int Run(string[] args)
    {
        var fileArgument = new Argument<string>("file") { Description = "File to re-encode." };
        var encodingArgument = new Argument<string?>("encoding")
        {
            Description = "Input encoding (utf8, utf8bom, cp1251, cp866, cp936, utf16, utf16be); detected by default.",
            Arity = ArgumentArity.ZeroOrOne,
        };
        var outputArgument = new Argument<string?>("output")
        {
            Description = "Output UTF-8 file (default: stdout.txt in --out-dir or current directory).",
            Arity = ArgumentArity.ZeroOrOne,
        };
        var outDirOption = new Option<string?>("--out-dir")
        {
            Description = "Directory for the default output file (default: current directory).",
        };

        var root = new RootCommand("decode — re-encode a file to UTF-8");
        root.Arguments.Add(fileArgument);
        root.Arguments.Add(encodingArgument);
        root.Arguments.Add(outputArgument);
        root.Options.Add(outDirOption);
        root.SetAction(parse =>
        {
            var result = DecodeService.Decode(
                parse.GetValue(fileArgument)!,
                parse.GetValue(encodingArgument),
                parse.GetValue(outputArgument),
                parse.GetValue(outDirOption));
            Console.WriteLine($"decode: enc={result.Encoding} in={result.Input} bytes={result.Bytes} out={result.Output}");
            return 0;
        });

        var invocation = new InvocationConfiguration { EnableDefaultExceptionHandler = false };
        return root.Parse(args).Invoke(invocation);
    }
}
