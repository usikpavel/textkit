using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using TextKit.Charsets;
using TextKit.Features.Text;

namespace TextKit.Features.Fetch;

/// <summary>Что получилось с одним URL: кодировка, размеры и путь файла или текст ошибки.</summary>
public sealed record FetchItem(
    string Url,
    bool Ok,
    string? Error,
    string? Out,
    string? Charset,
    int? Score,
    bool? Trusted,
    string? Decompress,
    long Bytes,
    int? Chars);

/// <summary>Итог загрузки: ошибка разбора аргументов или список результатов по URL.</summary>
public sealed record FetchBatchResult(string? Error, IReadOnlyList<FetchItem> Items)
{
    public int ExitCode => Error is not null || Items.Any(item => !item.Ok) ? 1 : 0;
}

/// <summary>
/// Общая логика `fetch` для CLI и MCP: HttpClient (распаковка gzip/deflate — вручную по сигнатуре),
/// определение кодировки, по умолчанию HTML превращается в текст.
/// </summary>
public static class FetchService
{
    const string UserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120 Safari/537.36";

    static readonly HttpClient Client = CreateClient();
    static readonly Regex UnsafeName = new(@"[^\w.\-]+", RegexOptions.Compiled);

    public static FetchBatchResult Run(
        IReadOnlyList<string> urls,
        string? outFile,
        string? outDir,
        string? charset,
        string? profile,
        bool raw,
        bool keepHtml,
        int timeoutSeconds)
    {
        if (outFile is not null && outDir is not null)
            return new FetchBatchResult("--out and --out-dir cannot be used together", []);

        if (outFile is not null && urls.Count != 1)
            return new FetchBatchResult("--out is only for a single URL; use --out-dir for several URLs", []);

        var targets = new List<string>();
        if (outFile is not null)
        {
            targets.Add(Path.GetFullPath(outFile));
            Directory.CreateDirectory(Path.GetDirectoryName(targets[0])!);
        }
        else
        {
            var directory = outDir is null ? Directory.GetCurrentDirectory() : Path.GetFullPath(outDir);
            Directory.CreateDirectory(directory);
            targets.AddRange(urls.Select(url => Path.Combine(directory, Slug(url) + (raw ? ".raw" : ".txt"))));
        }

        var items = new List<FetchItem>();
        for (var index = 0; index < urls.Count; index++)
            items.Add(FetchOne(urls[index], targets[index], charset, profile, raw, keepHtml, timeoutSeconds));

        return new FetchBatchResult(null, items);
    }

    static FetchItem FetchOne(
        string url,
        string target,
        string? charset,
        string? profile,
        bool raw,
        bool keepHtml,
        int timeoutSeconds)
    {
        byte[] response;
        try
        {
            response = Fetch(url, timeoutSeconds);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or WebException)
        {
            return Failed(url, exception.GetType().Name);
        }

        var (data, how) = Decompress(response);

        if (raw)
        {
            File.WriteAllBytes(target, data);
            return new FetchItem(url, true, null, target, null, null, null, how, data.Length, null);
        }

        DecodedPage page;
        try
        {
            page = PageDecoder.Decode(data, charset, profile);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return Failed(url, exception.Message);
        }

        var text = keepHtml ? page.Text : HtmlToText.Convert(page.Text);
        File.WriteAllText(target, text, new UTF8Encoding(false));
        return new FetchItem(url, true, null, target, page.Charset, page.Score, page.Trusted, how, data.Length, text.Length);
    }

    static FetchItem Failed(string url, string error) =>
        new(url, false, error, null, null, null, null, null, 0, null);

    /// <summary>gzip/deflate → байты; возвращает (bytes, как распаковали).</summary>
    public static (byte[] Data, string How) Decompress(byte[] raw)
    {
        if (raw.Length >= 2 && raw[0] == 0x1F && raw[1] == 0x8B)
            return (Decompress(raw, new GZipStream(new MemoryStream(raw), CompressionMode.Decompress)), "gzip");

        if (raw.Length >= 1 && raw[0] == 0x78)
        {
            try
            {
                return (Decompress(raw, new ZLibStream(new MemoryStream(raw), CompressionMode.Decompress)), "deflate");
            }
            catch (InvalidDataException)
            {
                // не deflate — оставляем как есть
            }
        }

        return (raw, "none");
    }

    /// <summary>Имя файла из URL: безопасные символы + короткий хеш (разные URL не перетирают друг друга).</summary>
    public static string Slug(string url)
    {
        var baseName = Regex.Replace(url, "^https?://", string.Empty);
        baseName = UnsafeName.Replace(baseName, "_")[..Math.Min(UnsafeName.Replace(baseName, "_").Length, 80)].Trim('_');
        if (baseName.Length == 0)
            baseName = "page";

        var hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(url)))[..8].ToLowerInvariant();
        return $"{baseName}_{hash}";
    }

    static byte[] Fetch(string url, int timeoutSeconds)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = Client.Send(request, HttpCompletionOption.ResponseContentRead, timeout.Token);
        response.EnsureSuccessStatusCode();

        using var stream = response.Content.ReadAsStream(timeout.Token);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    static byte[] Decompress(byte[] raw, Stream decompressor)
    {
        using var stream = decompressor;
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    static HttpClient CreateClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "ru-RU,ru;q=0.9");
        client.Timeout = TimeSpan.FromMinutes(5);
        return client;
    }
}
