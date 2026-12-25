using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using TextKit.Common;

namespace TextKit.Features.Markdown;

/// <summary>Вид находки `md links check`: битая относительная ссылка на `.md` или `%20` в пути.</summary>
public static class MarkdownFindingKinds
{
    public const string BrokenLink = "broken-link";
    public const string Percent20 = "percent-20";
}

/// <summary>Одна находка проверки ссылок: файл, вид и цель ссылки (или слово с `%20`).</summary>
public sealed record MarkdownFinding(string File, string Kind, string Target);

/// <summary>Итог проверки: список находок; пустой список — документация чистая.</summary>
public sealed record MarkdownCheckResult(IReadOnlyList<MarkdownFinding> Findings);

/// <summary>Итог починки: файлы, в которых раскодирован `%20`.</summary>
public sealed record MarkdownFixResult(IReadOnlyList<string> Files);

/// <summary>
/// Проверка и починка markdown-документации: относительные ссылки на `.md`, которые не разрешаются,
/// и `%20` в путях (URL-кодирование, попавшее в имена файлов); огороженные блоки кода не проверяются.
/// </summary>
public sealed partial class MarkdownTools(ILogger<MarkdownTools> logger)
{
  static readonly string[] IgnoredDirs = [".git", "bin", "obj", "node_modules", "TestResults"];

  /// <summary>Проверка документации: находки и их запись в лог. changed — только эти файлы.</summary>
  public MarkdownCheckResult Check(string root, IReadOnlyList<string> excludes, IReadOnlySet<string>? changed = null)
  {
    var findings = new List<MarkdownFinding>();
    foreach (var relative in Collect(root, excludes))
    {
      if (changed is not null && !changed.Contains(Full(root, relative)))
        continue;

      var text = OutsideFencedCode(Read(root, relative));
      foreach (var target in LinkTargets(text))
      {
        var path = target.Split('#')[0].Trim().Trim('<', '>');
        if (!path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) || path.StartsWith("http", StringComparison.OrdinalIgnoreCase))
          continue;
        if (File.Exists(Resolve(root, relative, path)))
          continue;
        findings.Add(new MarkdownFinding(relative, MarkdownFindingKinds.BrokenLink, target));
        logger.LogWarning("broken link: {File} -> {Target}", relative, target);
      }

      foreach (var fragment in Percent20Fragments(text))
      {
        findings.Add(new MarkdownFinding(relative, MarkdownFindingKinds.Percent20, fragment));
        logger.LogWarning("%20 in path: {File} -> {Fragment}", relative, fragment);
      }
    }

    logger.LogInformation(findings.Count == 0 ? "No issues." : "Findings: {Count}.", findings.Count);
    return new MarkdownCheckResult(findings);
  }

  /// <summary>Раскодировать `%20` в путях (настоящие URL не трогаем).</summary>
  public MarkdownFixResult Fix(string root, IReadOnlyList<string> excludes)
  {
    var changed = new List<string>();
    foreach (var relative in Collect(root, excludes))
    {
      var path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
      var (text, hasBom) = Utf8TextFile.Read(path);
      var updated = DecodeOutsideFencedCode(text);
      if (updated == text)
        continue;
      Utf8TextFile.Write(path, updated, hasBom);
      changed.Add(relative);
      logger.LogInformation("fixed: {File}", relative);
    }

    logger.LogInformation("Files changed: {Count}.", changed.Count);
    return new MarkdownFixResult(changed);
  }

  IReadOnlyList<string> Collect(string root, IReadOnlyList<string> excludes)
  {
    var excluded = excludes
      .Where(item => !string.IsNullOrWhiteSpace(item))
      .Select(item => item.Replace('\\', '/').Trim('/'))
      .Where(item => item.Length > 0)
      .ToArray();
    var result = new List<string>();
    foreach (var file in Directory.EnumerateFiles(root, "*.md", SearchOption.AllDirectories))
    {
      var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
      if (relative.Split('/').Any(segment => IgnoredDirs.Contains(segment)))
        continue;
      if (excluded.Any(prefix => relative.Equals(prefix, StringComparison.Ordinal)
          || relative.StartsWith(prefix + "/", StringComparison.Ordinal)))
        continue;
      result.Add(relative);
    }

    result.Sort(StringComparer.Ordinal);
    return result;
  }

  static string Read(string root, string relative) =>
    Utf8TextFile.Read(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar))).Text;

  static string Full(string root, string relative) =>
    Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));

  static string Resolve(string root, string relative, string target)
  {
    var directory = Path.GetDirectoryName(relative) ?? "";
    return Path.GetFullPath(Path.Combine(root, directory, target.Replace('/', Path.DirectorySeparatorChar)));
  }

  /// <summary>Текст без огороженных блоков кода: содержимое блока заменено пробелами, переводы строк сохранены.</summary>
  static string OutsideFencedCode(string text)
  {
    var ranges = FencedCodeRanges(text);
    if (ranges.Count == 0)
      return text;

    var chars = text.ToCharArray();
    foreach (var (start, end) in ranges)
    {
      for (var i = start; i < end; i++)
      {
        if (chars[i] != '\n' && chars[i] != '\r')
          chars[i] = ' ';
      }
    }

    return new string(chars);
  }

  /// <summary>Раскодировать `%20` вне огороженных блоков кода: примеры в коде не правим.</summary>
  static string DecodeOutsideFencedCode(string text)
  {
    var ranges = FencedCodeRanges(text);
    if (ranges.Count == 0)
      return Decode(text);

    var result = new StringBuilder();
    var last = 0;
    foreach (var (start, end) in ranges)
    {
      result.Append(Decode(text[last..start]));
      result.Append(text[start..end]);
      last = end;
    }

    result.Append(Decode(text[last..]));
    return result.ToString();
  }

  /// <summary>
  /// Диапазоны огороженных блоков кода (``` и ~~~, от трёх символов, с языком и без):
  /// от строки открытия до закрывающей строки или конца текста.
  /// </summary>
  static List<(int Start, int End)> FencedCodeRanges(string text)
  {
    var ranges = new List<(int Start, int End)>();
    var position = 0;
    while (position < text.Length)
    {
      var next = LineEnd(text, position);
      var line = text[position..next].TrimEnd('\r', '\n');
      if (!TryOpenFence(line, out var fence))
      {
        position = next;
        continue;
      }

      var blockStart = position;
      position = next;
      while (position < text.Length)
      {
        next = LineEnd(text, position);
        line = text[position..next].TrimEnd('\r', '\n');
        position = next;
        if (IsCloseFence(line, fence))
          break;
      }

      ranges.Add((blockStart, position));
    }

    return ranges;
  }

  static int LineEnd(string text, int start)
  {
    var lineEnd = text.IndexOf('\n', start);
    return lineEnd < 0 ? text.Length : lineEnd + 1;
  }

  /// <summary>Открывающая строка fence: до трёх пробелов, три и более ` или ~; у ``` в info нет `.</summary>
  static bool TryOpenFence(string line, out (char Char, int Length) fence)
  {
    fence = default;
    var indent = LeadingSpaces(line);
    if (indent > 3 || indent >= line.Length)
      return false;
    var ch = line[indent];
    if (ch != '`' && ch != '~')
      return false;
    var length = 0;
    while (indent + length < line.Length && line[indent + length] == ch)
      length++;
    if (length < 3)
      return false;
    if (ch == '`' && line[(indent + length)..].Contains('`'))
      return false;
    fence = (ch, length);
    return true;
  }

  /// <summary>Закрывающая строка: тот же символ, не короче открытия, дальше только пробелы и табы.</summary>
  static bool IsCloseFence(string line, (char Char, int Length) fence)
  {
    var indent = LeadingSpaces(line);
    if (indent > 3)
      return false;
    var length = 0;
    while (indent + length < line.Length && line[indent + length] == fence.Char)
      length++;
    if (length < fence.Length)
      return false;
    for (var i = indent + length; i < line.Length; i++)
    {
      if (line[i] != ' ' && line[i] != '\t')
        return false;
    }

    return true;
  }

  static int LeadingSpaces(string line)
  {
    var indent = 0;
    while (indent < line.Length && line[indent] == ' ')
      indent++;
    return indent;
  }

  /// <summary>Цели markdown-ссылок `](…)`; скобки внутри пути учитываются.</summary>
  static IEnumerable<string> LinkTargets(string text)
  {
    for (var i = 0; i + 1 < text.Length; i++)
    {
      if (text[i] != ']' || text[i + 1] != '(')
        continue;

      var depth = 0;
      var j = i + 2;
      for (; j < text.Length; j++)
      {
        if (text[j] == '(')
          depth++;
        else if (text[j] == ')')
        {
          if (depth == 0)
            break;
          depth--;
        }
      }

      if (j < text.Length)
        yield return text[(i + 2)..j];
      i = j;
    }
  }

  /// <summary>Слова-пути с `%20` вне настоящих URL (в URL это кодирование, в прозе — упоминание).</summary>
  static IEnumerable<string> Percent20Fragments(string text)
  {
    var last = 0;
    foreach (Match match in Url().Matches(text))
    {
      foreach (var fragment in Fragments(text[last..match.Index]))
        yield return fragment;
      last = match.Index + match.Value.Length;
    }

    foreach (var fragment in Fragments(text[last..]))
      yield return fragment;

    static IEnumerable<string> Fragments(string segment)
    {
      foreach (Match match in Percent20Word().Matches(segment))
      {
        if (IsPathWord(match.Value))
          yield return match.Value;
      }
    }
  }

  static string Decode(string text)
  {
    var result = new StringBuilder();
    var last = 0;
    foreach (Match match in Url().Matches(text))
    {
      result.Append(DecodeSegment(text[last..match.Index]));
      result.Append(match.Value);
      last = match.Index + match.Value.Length;
    }

    result.Append(DecodeSegment(text[last..]));
    return result.ToString();
  }

  /// <summary>`%20` → пробел только внутри слов-путей: в прозе `%20` — упоминание, его не трогаем.</summary>
  static string DecodeSegment(string segment) =>
    Percent20Word().Replace(segment, match => IsPathWord(match.Value)
      ? match.Value.Replace("%20", " ", StringComparison.Ordinal)
      : match.Value);

  /// <summary>Слово-путь: с разделителем каталогов или с расширением `.md` (иначе это упоминание в прозе).</summary>
  static bool IsPathWord(string word) =>
    word.Contains('/') || word.EndsWith(".md", StringComparison.OrdinalIgnoreCase);

  [GeneratedRegex(@"https?://[^\s`)\]]+")]
  private static partial Regex Url();

  [GeneratedRegex(@"[^\s`()\[\]<>]*%20[^\s`()\[\]<>]*")]
  private static partial Regex Percent20Word();
}
