using Microsoft.Extensions.Logging;
using TextKit.Charsets;

namespace TextKit.Features.Conversion.Cli;

/// <summary>
/// Обходит файлы, печатает по строке на файл. Код возврата: 0 — нарушений нет,
/// 1 — есть файлы, требующие конвертации (режим проверки).
/// </summary>
public static class ConvertCommand
{
    public static int Run(ConversionRequest request, BomConverter converter, ILogger logger)
    {
        var batch = BomBatch.Run(request, converter);
        foreach (var result in batch.Files)
        {
            if (result.Status == ConversionStatus.WouldConvert)
                logger.LogWarning("{File}: {Encoding} — {Action}", result.Path, Describe(result.Detected), Describe(result.Status));
            else
                logger.LogInformation("{File}: {Encoding} — {Action}", result.Path, Describe(result.Detected), Describe(result.Status));
        }

        if (request.Check)
            logger.LogInformation("Scanned files: {Total}; need conversion: {Violations}.", batch.Scanned, batch.Violations);

        return batch.Violations > 0 ? 1 : 0;
    }

    static string Describe(EncodingKind? kind) => kind switch
    {
        EncodingKind.Utf8 => "utf-8",
        EncodingKind.Utf8Bom => "utf-8 BOM",
        EncodingKind.Utf16Le => "utf-16 LE",
        EncodingKind.Utf16Be => "utf-16 BE",
        EncodingKind.Utf32Le => "utf-32 LE",
        EncodingKind.Utf32Be => "utf-32 BE",
        EncodingKind.Cp1251 => "cp1251",
        EncodingKind.Binary => "binary",
        null => "—",
        _ => kind?.ToString() ?? "—",
    };

    static string Describe(ConversionStatus status) => status switch
    {
        ConversionStatus.Converted => "converted to UTF-8 with BOM",
        ConversionStatus.AlreadyUtf8Bom => "already UTF-8 with BOM",
        ConversionStatus.WouldConvert => "needs conversion",
        ConversionStatus.SkippedBinary => "skipped: binary file",
        ConversionStatus.SkippedBatch => "skipped: .cmd/.bat — BOM breaks the first line",
        _ => status.ToString(),
    };
}
