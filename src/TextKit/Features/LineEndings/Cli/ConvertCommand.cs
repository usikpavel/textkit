using Microsoft.Extensions.Logging;

namespace TextKit.Features.LineEndings.Cli;

/// <summary>
/// Обходит файлы по переданным путям, приводит переводы строк и печатает итог одной строкой.
/// Код возврата: 0 — всё обработано, 1 — были файлы, которые не удалось переписать.
/// </summary>
public static class ConvertCommand
{
    public static int Run(
        IReadOnlyList<string> paths,
        LineEndingKind target,
        bool list,
        bool check,
        LineEndingNormalizer normalizer,
        ILogger logger)
    {
        var result = LineEndingBatch.Run(paths, target, write: !check, normalizer);

        if (list)
        {
            foreach (var file in result.Files)
                logger.LogInformation("{File}", file);
        }

        foreach (var error in result.Errors)
            logger.LogWarning("{Error}", error);

        logger.LogInformation(
            check
                ? "scanned: {Scanned}, would change to {Target}: {Converted}, failed: {Failed}"
                : "scanned: {Scanned}, converted to {Target}: {Converted}, failed: {Failed}",
            result.Scanned,
            target.ToArgument(),
            result.Changed,
            result.Failed);

        return result.Failed > 0 || (check && result.Changed > 0) ? 1 : 0;
    }
}
