using System.Text;
using System.Text.RegularExpressions;
using UtfUnknown;

namespace TextKit.Charsets;

/// <summary>Результат определения кодировки: текст, кодировка, оценка и доверяем ли мы ей.</summary>
public sealed record DecodedPage(string Text, string Charset, int Score, bool Trusted);

/// <summary>
/// Определение кодировки первоисточника. Порядок: BOM, принудительная кодировка, принудительный
/// профиль, `meta charset`, строгий UTF-8, затем статистический детектор `UTF.Unknown` с профилями
/// (диапазоны Unicode и кодировки-кандидаты). Без `meta` и `--charset` кодировка считается подобранной.
/// **`iso-8859-5` в кандидатах нет**: она декодирует любой байт в кириллицу и обманывает оценку.
/// </summary>
public static class PageDecoder
{
	static readonly Regex Mojibake = new("[\\u2500-\\u259F\\uFFFD]", RegexOptions.Compiled);
	static readonly Regex MetaCharsetPattern = new("charset=[\"']?([\\w-]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	public static string? MetaCharset(byte[] raw)
	{
		var head = Encoding.ASCII.GetString(raw, 0, Math.Min(raw.Length, 16384));
		var match = MetaCharsetPattern.Match(head);
		return match.Success ? match.Groups[1].Value.ToLowerInvariant() : null;
	}

	public static DecodedPage Decode(byte[] raw, string? forced, string? profileName = null)
	{
		if (EncodingCatalog.HasUtf8Bom(raw))
			raw = raw[3..];
		else if (EncodingCatalog.HasUtf16LeBom(raw) || EncodingCatalog.HasUtf16BeBom(raw))
			forced ??= "utf-16";

		if (!string.IsNullOrEmpty(forced))
			return DecodeWith(raw, forced, trusted: true);

		if (!string.IsNullOrEmpty(profileName))
		{
			var profile = LanguageProfiles.Find(profileName)
				?? throw new ArgumentException(
					$"unknown profile: {profileName}; available: {string.Join(", ", LanguageProfiles.All.Select(item => item.Name))}");
			return Detect(raw, profile);
		}

		var meta = MetaCharset(raw);
		if (meta is not null)
		{
			var text = EncodingCatalog.TryDecode(raw, meta);
			if (text is not null && !Mojibake.IsMatch(text))
				return new DecodedPage(text, meta, Score(text, ProfileFor(meta)), true);
		}

		var utf8 = EncodingCatalog.TryDecodeStrict(raw, 65001);
		if (utf8 is not null)
			return new DecodedPage(utf8, "utf-8", Score(utf8), meta is null);

		return Detect(raw, null);
	}

	/// <summary>
	/// Доля не-ASCII букв в ожидаемых диапазонах профиля (в процентах) минус штраф за `U+FFFD`,
	/// символы рамок CP866 и непечатные. ASCII-разметка в знаменатель не входит.
	/// Без профиля ожидаемыми считаются диапазоны всех профилей.
	/// </summary>
	public static int Score(string text, LanguageProfile? profile = null)
	{
		var letters = 0;
		var expected = 0;
		var junk = 0;
		foreach (var symbol in text)
		{
			if (!char.IsLetter(symbol) || symbol < 0x80)
			{
				if (IsJunk(symbol))
					junk++;
				continue;
			}

			letters++;
			if (profile?.Contains(symbol) ?? LanguageProfiles.IsExpected(symbol))
				expected++;
		}

		var share = letters == 0 ? 0 : (int)Math.Round(100.0 * expected / letters);
		return share - 8 * junk;
	}

	static DecodedPage DecodeWith(byte[] raw, string charset, bool trusted)
	{
		var text = EncodingCatalog.TryDecode(raw, charset)
			?? throw new ArgumentException($"unknown encoding: {charset}");
		return new DecodedPage(text, charset, Score(text, ProfileFor(charset)), trusted);
	}

	/// <summary>
	/// Статистический детектор `UTF.Unknown`; профиль (если задан) ограничивает кодировки-кандидаты.
	/// Без профиля берётся ответ детектора как есть — он знает больше кодировок, чем описано профилями.
	/// </summary>
	static DecodedPage Detect(byte[] raw, LanguageProfile? profile)
	{
		var result = CharsetDetector.DetectFromBytes(raw);
		var details = result.Details.Where(detail => detail.Encoding is not null);
		var matching = profile is null
			? details
			: details.Where(detail => detail.Encoding is { } encoding && profile.ContainsCodePage(encoding.CodePage));
		var chosen = matching.OrderByDescending(detail => detail.Confidence).FirstOrDefault();

		if (chosen?.Encoding is { } detected)
		{
			var (charset, encoding) = Normalize(raw, detected);
			var text = encoding.GetString(raw);
			return new DecodedPage(text, charset, Score(text, profile ?? LanguageProfiles.FindByCodePage(encoding.CodePage)), false);
		}

		if (profile is not null)
			throw new InvalidOperationException($"profile {profile.Name}: encoding not detected");

		return new DecodedPage(Encoding.UTF8.GetString(raw), "utf-8/replace", -1, false);
	}

	/// <summary>
	/// Ответ детектора → кодировка из профиля. `gb18030` — надмножество GBK, `ks_c_5601-1987` —
	/// надмножество EUC-KR: если байты декодируются узкой кодировкой, возвращаем её.
	/// </summary>
	static (string Charset, Encoding Encoding) Normalize(byte[] raw, Encoding detected)
	{
		if (detected.CodePage == 54936 && EncodingCatalog.TryDecodeStrict(raw, 936) is not null)
			return ("gbk", Encoding.GetEncoding(936));

		if (detected.CodePage == 949 && EncodingCatalog.TryDecodeStrict(raw, 51949) is not null)
			return ("euc-kr", Encoding.GetEncoding(51949));

		return (EncodingCatalog.CanonicalName(detected.CodePage, detected.WebName), detected);
	}

	static LanguageProfile? ProfileFor(string charset) =>
		LanguageProfiles.FindByCodePage(EncodingCatalog.Resolve(charset).CodePage);

	static bool IsJunk(char symbol) =>
		symbol == '\uFFFD'
		|| (symbol is >= '\u2500' and <= '\u259F')
		|| (char.IsControl(symbol) && symbol is not ('\r' or '\n' or '\t'));

}
