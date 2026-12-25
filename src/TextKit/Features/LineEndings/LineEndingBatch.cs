namespace TextKit.Features.LineEndings;

/// <summary>Итог пакетной обработки переводов строк: сколько файлов просмотрено и что изменилось.</summary>
public sealed record LineEndingBatchResult(
    LineEndingKind Target,
    int Scanned,
    int Changed,
    int Failed,
    IReadOnlyList<string> Files,
    IReadOnlyList<string> Errors);

/// <summary>Общий проход по файлам для CLI и MCP: собирает список, нормализует, копит ошибки.</summary>
public static class LineEndingBatch
{
    public static LineEndingBatchResult Run(
        IReadOnlyList<string> paths,
        LineEndingKind target,
        bool write,
        LineEndingNormalizer normalizer)
    {
        var files = Collect(paths);
        var changed = new List<string>();
        var errors = new List<string>();

        foreach (var file in files)
        {
            try
            {
                var result = normalizer.Normalize(file, target, write);
                if (result.Status == NormalizationStatus.Converted)
                    changed.Add(result.Path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                errors.Add($"{file}: {exception.Message}");
            }
        }

        return new LineEndingBatchResult(target, files.Count, changed.Count, errors.Count, changed, errors);
    }

    /// <summary>
    /// Собирает файлы по всем путям до начала работы: путь без файлов — исключение,
    /// иначе часть списка осталась бы уже переписанной.
    /// Один и тот же файл, попавший в два пути, обрабатывается один раз.
    /// </summary>
    static List<string> Collect(IReadOnlyList<string> paths)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var files = new List<string>();

        foreach (var path in paths)
        {
            var collected = FileWalker.Collect(path);
            if (collected.Count == 0)
                throw new FileNotFoundException($"Files not found: {path}.");

            foreach (var file in collected)
                if (seen.Add(file))
                    files.Add(file);
        }

        return files;
    }
}
