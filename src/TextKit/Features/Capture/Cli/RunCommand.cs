using System.Text;
using TextKit.Charsets;

namespace TextKit.Features.Capture.Cli;

/// <summary>
/// Runs an external command: consumes leading `--enc` and `--out-dir`, the rest is the command line.
/// </summary>
public static class RunCommand
{
    public static int Execute(string[] args)
    {
        string? encoding = null;
        string? outDir = null;
        var start = 0;
        while (start < args.Length)
        {
            if (args[start] == "--enc" && start + 1 < args.Length)
            {
                encoding = args[start + 1];
                start += 2;
            }
            else if (args[start] == "--out-dir" && start + 1 < args.Length)
            {
                outDir = args[start + 1];
                start += 2;
            }
            else
            {
                break;
            }
        }

        var parts = args[start..];
        if (parts.Length == 0)
        {
            Console.WriteLine("error: no command given");
            return 2;
        }

        // `@<file>` is a ready command line with quotes and operators; other arguments are re-quoted
        // so a space inside an argument (a path with worktree) does not split it.
        var commandLine = parts[0].StartsWith('@')
            ? File.ReadAllText(Path.GetFullPath(parts[0][1..]), Encoding.UTF8).Trim()
            : CommandLine.Join(parts);

        var capture = ProcessCapture.Run(commandLine);
        var outEncoding = encoding ?? ConsoleEncodings.Detect(capture.StandardOutput);
        var errEncoding = encoding ?? ConsoleEncodings.Detect(capture.StandardError);
        var directory = OutputPaths.Resolve(outDir);
        var stdoutPath = OutputWriter.Write(OutputPaths.Stdout(directory), capture.StandardOutput, outEncoding);
        var stderrPath = OutputWriter.Write(OutputPaths.Stderr(directory), capture.StandardError, errEncoding);

        Console.WriteLine(
            $"run: exit={capture.ExitCode} enc={outEncoding} out={stdoutPath} outbytes={capture.StandardOutput.Length} err={stderrPath} errbytes={capture.StandardError.Length}");

        return capture.ExitCode;
    }
}
