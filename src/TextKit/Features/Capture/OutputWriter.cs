using System.Text;
using TextKit.Charsets;

namespace TextKit.Features.Capture;

/// <summary>Output directory for UTF-8 files: explicit `--out-dir` or the current directory.</summary>
public static class OutputPaths
{
    public static string Resolve(string? outDir)
        => string.IsNullOrWhiteSpace(outDir)
            ? Path.GetFullPath(Directory.GetCurrentDirectory())
            : Path.GetFullPath(outDir);

    public static string Stdout(string outDir) => Ensure(outDir, "stdout.txt");

    public static string Stderr(string outDir) => Ensure(outDir, "stderr.txt");

    public static string Suspect(string outDir) => Ensure(outDir, "suspect.txt");

    static string Ensure(string directory, string name)
    {
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, name);
    }
}

/// <summary>Writes captured bytes as UTF-8 without BOM: the file is read directly by the agent.</summary>
public static class OutputWriter
{
    static readonly UTF8Encoding NoBom = new(false);

    public static string Write(string path, byte[] bytes, string encoding)
    {
        var text = bytes.Length == 0 ? string.Empty : ConsoleEncodings.ByName(encoding).GetString(bytes);
        if (text.Length > 0 && text[0] == '\uFEFF')
            text = text[1..];

        return WriteText(path, text);
    }

    public static string WriteText(string path, string text)
    {
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, NoBom.GetBytes(text));
        return full;
    }
}
