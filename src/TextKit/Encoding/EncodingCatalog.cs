using System.Text;

namespace TextKit.Charsets;

/// <summary>
/// Общий каталог кодировок: BOM, строгий UTF-8, имена кодировок и кодовые страницы.
/// Одна точка правды для определения кодировки файла, вывода консоли и страницы первоисточника.
/// </summary>
public static class EncodingCatalog
{
    static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    static readonly byte[] Utf32LeBom = [0xFF, 0xFE, 0x00, 0x00];
    static readonly byte[] Utf32BeBom = [0x00, 0x00, 0xFE, 0xFF];
    static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];
    static readonly byte[] Utf16LeBom = [0xFF, 0xFE];
    static readonly byte[] Utf16BeBom = [0xFE, 0xFF];

    static EncodingCatalog() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static bool HasUtf32LeBom(ReadOnlySpan<byte> bytes) => bytes.StartsWith(Utf32LeBom);

    public static bool HasUtf32BeBom(ReadOnlySpan<byte> bytes) => bytes.StartsWith(Utf32BeBom);

    public static bool HasUtf8Bom(ReadOnlySpan<byte> bytes) => bytes.StartsWith(Utf8Bom);

    public static bool HasUtf16LeBom(ReadOnlySpan<byte> bytes) => bytes.StartsWith(Utf16LeBom);

    public static bool HasUtf16BeBom(ReadOnlySpan<byte> bytes) => bytes.StartsWith(Utf16BeBom);

    public static bool IsStrictUtf8(ReadOnlySpan<byte> bytes)
    {
        try
        {
            StrictUtf8.GetCharCount(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    /// <summary>Имя кодировки → объект. Привычные имена переводятся в номера кодовых страниц.</summary>
    public static Encoding Resolve(string charset) => charset.ToLowerInvariant() switch
    {
        "utf-8" or "utf8" => Encoding.UTF8,
        "utf8bom" => new UTF8Encoding(true),
        "utf-16" or "utf-16le" or "utf16" => Encoding.Unicode,
        "utf-16be" or "utf16be" => Encoding.BigEndianUnicode,
        "cp1250" or "windows-1250" => Encoding.GetEncoding(1250),
        "cp1251" or "windows-1251" => Encoding.GetEncoding(1251),
        "cp1252" or "windows-1252" => Encoding.GetEncoding(1252),
        "cp1255" or "windows-1255" => Encoding.GetEncoding(1255),
        "cp1256" or "windows-1256" => Encoding.GetEncoding(1256),
        "koi8-r" or "koi8r" => Encoding.GetEncoding(20866),
        "cp866" or "ibm866" => Encoding.GetEncoding(866),
        "cp936" => Encoding.GetEncoding(936),
        "shift_jis" or "shift-jis" or "sjis" or "x-sjis" => Encoding.GetEncoding(932),
        "euc-jp" or "x-euc-jp" => Encoding.GetEncoding(51932),
        "gbk" or "gb2312" or "gb_2312-80" or "x-gbk" => Encoding.GetEncoding(936),
        "gb18030" => Encoding.GetEncoding(54936),
        "big5" or "big-5" or "x-x-big5" => Encoding.GetEncoding(950),
        "euc-kr" or "euckr" => Encoding.GetEncoding(51949),
        "ks_c_5601-1987" or "cp949" or "uhc" => Encoding.GetEncoding(949),
        "iso-8859-15" or "iso8859-15" or "latin9" => Encoding.GetEncoding(28605),
        "iso-8859-1" or "iso8859-1" or "latin1" => Encoding.GetEncoding(28591),
        _ => Encoding.GetEncoding(charset),
    };

    public static string? TryDecode(byte[] raw, string charset)
    {
        try
        {
            return Resolve(charset).GetString(raw);
        }
        catch (Exception exception) when (exception is ArgumentException or DecoderFallbackException or NotSupportedException)
        {
            return null;
        }
    }

    public static string? TryDecodeStrict(byte[] raw, int codePage)
    {
        try
        {
            var encoding = codePage == 65001
                ? new UTF8Encoding(false, true)
                : Encoding.GetEncoding(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            return encoding.GetString(raw);
        }
        catch (Exception exception) when (exception is ArgumentException or DecoderFallbackException or NotSupportedException)
        {
            return null;
        }
    }

    public static string CanonicalName(int codePage, string fallback) => codePage switch
    {
        65001 => "utf-8",
        1200 => "utf-16",
        1250 => "cp1250",
        1251 => "cp1251",
        1252 => "cp1252",
        1255 => "cp1255",
        1256 => "cp1256",
        20866 => "koi8-r",
        866 => "cp866",
        932 => "shift_jis",
        51932 => "euc-jp",
        936 => "gbk",
        54936 => "gb18030",
        950 => "big5",
        51949 => "euc-kr",
        949 => "ks_c_5601-1987",
        28605 => "iso-8859-15",
        _ => fallback.ToLowerInvariant(),
    };
}
