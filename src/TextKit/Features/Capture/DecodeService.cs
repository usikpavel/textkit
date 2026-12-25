using TextKit.Charsets;

namespace TextKit.Features.Capture;

/// <summary>Итог декодирования файла: что прочитано, какой кодировкой и куда записан UTF-8.</summary>
public sealed record DecodeResult(string Input, string Encoding, long Bytes, string Output);

/// <summary>Общая логика `decode` для CLI и MCP: прочитать файл, определить кодировку и записать UTF-8.</summary>
public static class DecodeService
{
    public static DecodeResult Decode(string file, string? encoding, string? output, string? outDir)
    {
        var input = Path.GetFullPath(file);
        var bytes = File.ReadAllBytes(input);
        var detected = encoding ?? ConsoleEncodings.Detect(bytes);
        var target = output is null
            ? OutputPaths.Stdout(OutputPaths.Resolve(outDir))
            : Path.GetFullPath(output);
        var path = OutputWriter.Write(target, bytes, detected);
        return new DecodeResult(input, detected, bytes.Length, path);
    }
}
