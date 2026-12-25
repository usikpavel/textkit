using System.Diagnostics;
using System.Text;
using TUnit.Assertions;
using TUnit.Core;

namespace TextKit.Tests;

/// <summary>
/// `run` end-to-end: arguments with cmd metacharacters (`%`, `|`) reach the command unchanged
/// through the textkit executable and `CommandLine.Join`.
/// </summary>
public sealed class LauncherTests
{
    [Test]
    public async Task Percent_And_Pipe_Reach_Command_Unchanged()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var executable = Path.Combine(
            AppContext.BaseDirectory,
            OperatingSystem.IsWindows() ? "textkit.exe" : "textkit");
        await Assert.That(File.Exists(executable)).IsTrue();

        var outDir = Path.Combine(Path.GetTempPath(), "textkit-run-" + Path.GetRandomFileName());
        Directory.CreateDirectory(outDir);
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = executable,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = outDir,
            };
            startInfo.ArgumentList.Add("run");
            startInfo.ArgumentList.Add("--out-dir");
            startInfo.ArgumentList.Add(outDir);
            startInfo.ArgumentList.Add("echo");
            startInfo.ArgumentList.Add("--format=%h|%ad|%s");

            using var process = Process.Start(startInfo)!;
            var stdout = await process.StandardOutput.ReadToEndAsync();
            var stderr = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            await Assert.That(process.ExitCode).IsEqualTo(0);
            await Assert.That(stdout).Contains("run: exit=0");
            await Assert.That(stderr).IsEmpty();

            var captured = await File.ReadAllTextAsync(Path.Combine(outDir, "stdout.txt"), Encoding.UTF8);
            await Assert.That(captured).Contains("%h|%ad|%s");
        }
        finally
        {
            Directory.Delete(outDir, recursive: true);
        }
    }
}
