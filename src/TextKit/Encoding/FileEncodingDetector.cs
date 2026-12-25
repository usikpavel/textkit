namespace TextKit.Charsets;

/// <summary>
/// Определяет кодировку по содержимому: BOM (UTF-32/UTF-8/UTF-16), строгий UTF-8 без BOM, иначе CP1251.
/// Нулевой байт без опознанного BOM — бинарный файл; кодировку не угадываем.
/// </summary>
public static class FileEncodingDetector
{
    public static EncodingKind Detect(ReadOnlySpan<byte> bytes)
    {
        // UTF-32 LE начинается с того же FF FE, что и UTF-16 LE, — четыре байта проверяем первыми.
        if (EncodingCatalog.HasUtf32LeBom(bytes))
            return EncodingKind.Utf32Le;
        if (EncodingCatalog.HasUtf32BeBom(bytes))
            return EncodingKind.Utf32Be;
        if (EncodingCatalog.HasUtf8Bom(bytes))
            return EncodingKind.Utf8Bom;
        if (EncodingCatalog.HasUtf16LeBom(bytes))
            return EncodingKind.Utf16Le;
        if (EncodingCatalog.HasUtf16BeBom(bytes))
            return EncodingKind.Utf16Be;

        if (bytes.Contains((byte)0))
            return EncodingKind.Binary;

        return EncodingCatalog.IsStrictUtf8(bytes) ? EncodingKind.Utf8 : EncodingKind.Cp1251;
    }
}
