using TextKit.Features.Conversion.Cli;

namespace TextKit.Features.Conversion;

/// <summary>Итог пакетной конвертации в UTF-8 с BOM: сколько файлов просмотрено и что требует правки.</summary>
public sealed record BomBatchResult(int Scanned, int Violations, IReadOnlyList<ConversionResult> Files);

/// <summary>Общий проход по файлам для CLI и MCP: собирает список и конвертирует (или проверяет).</summary>
public static class BomBatch
{
    public static BomBatchResult Run(ConversionRequest request, BomConverter converter)
    {
        var files = FileTargets.Collect(request.Path, request.Filter, request.Recurse);
        if (files.Count == 0)
            throw new FileNotFoundException($"Files not found: {request.Path} (pattern {request.Filter}).");

        var results = files.Select(file => converter.Convert(file, request.Check)).ToList();
        var violations = results.Count(result => result.Status == ConversionStatus.WouldConvert);
        return new BomBatchResult(files.Count, violations, results);
    }
}
