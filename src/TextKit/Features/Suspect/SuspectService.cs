using TextKit.Charsets;
using TextKit.Features.Capture;

namespace TextKit.Features.Suspect;

/// <summary>Итог проверки файла на порчу кодировки: профиль, строки и путь файла с находками.</summary>
public sealed record SuspectResult(
    string Profile,
    string Encoding,
    string Input,
    int Lines,
    IReadOnlyList<string> Suspects,
    string Output);

/// <summary>
/// Общая логика `suspect` для CLI и MCP: найти строки с признаками порчи кодировки и записать их
/// в `suspect.txt`. Профиль: `--profile` или `.console-utf8.json` в текущем каталоге; файла нет — кириллица.
/// </summary>
public static class SuspectService
{
    public static SuspectResult Check(string file, string? profilePath, string? outDir)
    {
        var input = Path.GetFullPath(file);
        var bytes = File.ReadAllBytes(input);
        var encoding = ConsoleEncodings.Detect(bytes);
        var text = ConsoleEncodings.ByName(encoding).GetString(bytes);
        var resolvedProfile = profilePath
            ?? Path.Combine(Directory.GetCurrentDirectory(), ".console-utf8.json");
        var profile = SuspectProfile.Load(resolvedProfile);
        var encodingMismatch = profile.Encoding is { Length: > 0 } expected && !Matches(expected, encoding);

        var suspects = new List<string>();
        var lines = 0;
        foreach (var line in text.Split('\n'))
        {
            lines++;
            if (encodingMismatch || MojibakeDetector.IsSuspect(line, profile))
                suspects.Add($"{lines}: {line.TrimEnd('\r')}");
        }

        if (encodingMismatch && suspects.Count == 0)
            suspects.Add($"1: encoding={encoding}, expected={profile.Encoding}");

        var directory = OutputPaths.Resolve(outDir);
        var path = OutputWriter.WriteText(OutputPaths.Suspect(directory), string.Join(Environment.NewLine, suspects));
        return new SuspectResult(profile.Name, encoding, input, lines, suspects, path);
    }

    static bool Matches(string expected, string detected)
    {
        var normalized = expected.Replace("-", string.Empty).ToLowerInvariant();
        return normalized switch
        {
            "utf8" => detected is "utf8" or "utf8bom",
            "utf16" => detected is "utf16" or "utf16be",
            _ => normalized == detected,
        };
    }
}
