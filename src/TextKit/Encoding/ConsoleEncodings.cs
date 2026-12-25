using System.Text;

namespace TextKit.Charsets;

/// <summary>
/// Кодировки, в которых команда может отдать вывод: имя из `--enc` и определение по байтам.
/// </summary>
public static class ConsoleEncodings
{
    public static Encoding ByName(string name) => name.ToLowerInvariant() switch
    {
        "utf8" => new UTF8Encoding(false),
        "utf8bom" => new UTF8Encoding(true),
        "cp1251" => Encoding.GetEncoding(1251),
        "cp866" => Encoding.GetEncoding(866),
        "cp936" => Encoding.GetEncoding(936),
        "utf16" => Encoding.Unicode,
        "utf16be" => Encoding.BigEndianUnicode,
        _ => throw new ArgumentException($"unknown encoding: {name}", nameof(name)),
    };

    /// <summary>BOM → UTF-16/UTF-8; иначе строгий UTF-8; иначе CP866 (кодовая страница консоли).</summary>
    public static string Detect(byte[] bytes)
    {
        if (EncodingCatalog.HasUtf16LeBom(bytes))
            return "utf16";
        if (EncodingCatalog.HasUtf16BeBom(bytes))
            return "utf16be";
        if (EncodingCatalog.HasUtf8Bom(bytes))
            return "utf8bom";

        return EncodingCatalog.IsStrictUtf8(bytes) ? "utf8" : "cp866";
    }
}
