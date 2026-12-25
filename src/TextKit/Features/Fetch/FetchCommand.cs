namespace TextKit.Features.Fetch;

/// <summary>
/// CLI-обёртка `fetch`: печатает отчёт по каждому URL строками `OK`/`ERR`.
/// Логика загрузки — в <see cref="FetchService"/>.
/// </summary>
public static class FetchCommand
{
    public static int Execute(
        IReadOnlyList<string> urls,
        string? outFile,
        string? outDir,
        string? charset,
        string? profile,
        bool raw,
        bool keepHtml,
        int timeoutSeconds)
    {
        var batch = FetchService.Run(urls, outFile, outDir, charset, profile, raw, keepHtml, timeoutSeconds);
        if (batch.Error is not null)
        {
            Console.WriteLine($"ERR  {batch.Error}");
            return 1;
        }

        foreach (var item in batch.Items)
        {
            if (!item.Ok)
            {
                Console.WriteLine($"ERR  url={item.Url} error={item.Error}");
                continue;
            }

            if (item.Charset is null)
            {
                Console.WriteLine($"OK   enc=raw decompress={item.Decompress} bytes={item.Bytes} out={item.Out}");
                continue;
            }

            var flag = item.Trusted == true ? string.Empty : "  [!] encoding guessed";
            Console.WriteLine(
                $"OK   enc={item.Charset} score={item.Score} decompress={item.Decompress} bytes={item.Bytes} chars={item.Chars} out={item.Out}{flag}");
        }

        return batch.ExitCode;
    }
}
