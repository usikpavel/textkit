using System.ComponentModel;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using TextKit.Common;
using TextKit.Features.Capture;
using TextKit.Features.Conversion;
using TextKit.Features.Conversion.Cli;
using TextKit.Features.Fetch;
using TextKit.Features.LineEndings;
using TextKit.Features.Markdown;
using TextKit.Features.Suspect;

namespace TextKit.Features.Mcp;

/// <summary>
/// MCP tools over the same features as the CLI commands. Paths and output directories are explicit
/// call arguments; nothing is read from harness files or environment variables.
/// </summary>
[McpServerToolType]
public sealed class TextKitTools(
    LineEndingNormalizer lineEndings,
    BomConverter bom,
    MarkdownTools markdown,
    ILogger<TextKitTools> logger)
{
    static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    [McpServerTool(Name = "text_eol")]
    [Description("Normalize line endings in a file or directory: crlf (default) or lf. Binary files are skipped. " +
                 "Use check=true to only report files that would change, without writing.")]
    public string Eol(
        [Description("File or directory to process.")] string path,
        [Description("Target line ending: crlf or lf (default: crlf).")] string? eol = null,
        [Description("Check only: report files that would change, write nothing.")] bool check = false)
    {
        logger.LogInformation("text_eol: path={Path}, eol={Eol}, check={Check}", path, eol, check);
        try
        {
            var target = LineEndingKindExtensions.Parse(eol ?? "crlf");
            var result = LineEndingBatch.Run([path], target, write: !check, lineEndings);
            return Json(new
            {
                target = target.ToArgument(),
                check,
                scanned = result.Scanned,
                changed = result.Changed,
                failed = result.Failed,
                files = result.Files,
                errors = result.Errors,
            });
        }
        catch (Exception exception) when (IsUserError(exception))
        {
            return Error(exception);
        }
    }

    [McpServerTool(Name = "text_bom")]
    [Description("Convert text files to UTF-8 with BOM: a .ps1 file with Cyrillic needs BOM for Windows PowerShell 5.1. " +
                 ".cmd/.bat files are never touched; binary files are skipped. Use check=true to only report files that need conversion.")]
    public string Bom(
        [Description("File or directory to process.")] string path,
        [Description("Check only: report files that need conversion, write nothing.")] bool check = false,
        [Description("Walk subdirectories of a directory.")] bool recurse = false,
        [Description("File name pattern for directory mode (default: *.ps1).")] string? filter = null)
    {
        logger.LogInformation("text_bom: path={Path}, check={Check}, recurse={Recurse}, filter={Filter}", path, check, recurse, filter);
        try
        {
            var request = new ConversionRequest(path, filter ?? "*.ps1", recurse, check);
            var result = BomBatch.Run(request, bom);
            return Json(new
            {
                check,
                scanned = result.Scanned,
                violations = result.Violations,
                files = result.Files.Select(file => new
                {
                    path = file.Path,
                    encoding = file.Detected?.ToString(),
                    status = file.Status.ToString(),
                }),
            });
        }
        catch (Exception exception) when (IsUserError(exception))
        {
            return Error(exception);
        }
    }

    [McpServerTool(Name = "text_decode")]
    [Description("Decode a file in an unknown encoding (CP1251, CP866, UTF-16 and others) to UTF-8 so it can be read as text. " +
                 "Detects the encoding unless encoding is given; writes a UTF-8 file and returns its path.")]
    public string Decode(
        [Description("File to re-encode.")] string file,
        [Description("Input encoding (utf8, utf8bom, cp1251, cp866, cp936, utf16, utf16be); detected by default.")] string? encoding = null,
        [Description("Output UTF-8 file (default: stdout.txt in outDir or the current directory).")] string? output = null,
        [Description("Directory for the default output file (default: current directory).")] string? outDir = null)
    {
        logger.LogInformation("text_decode: file={File}, encoding={Encoding}, outDir={OutDir}", file, encoding, outDir);
        try
        {
            return Json(DecodeService.Decode(file, encoding, output, outDir));
        }
        catch (Exception exception) when (IsUserError(exception))
        {
            return Error(exception);
        }
    }

    [McpServerTool(Name = "text_suspect")]
    [Description("Find lines with broken text encoding (mojibake, replacement chars, CP866 box drawing) in a captured output file. " +
                 "Returns the suspect lines and writes them to suspect.txt.")]
    public string Suspect(
        [Description("File to check (usually stdout.txt).")] string file,
        [Description("Profile JSON file (default: .console-utf8.json in the current directory, otherwise the Cyrillic profile).")] string? profile = null,
        [Description("Output directory for suspect.txt (default: current directory).")] string? outDir = null)
    {
        logger.LogInformation("text_suspect: file={File}, profile={Profile}, outDir={OutDir}", file, profile, outDir);
        try
        {
            return Json(SuspectService.Check(file, profile, outDir));
        }
        catch (Exception exception) when (IsUserError(exception))
        {
            return Error(exception);
        }
    }

    [McpServerTool(Name = "md_links")]
    [Description("Check or fix relative markdown links: broken links to .md files and %20 in paths; " +
                 "fenced code blocks (``` and ~~~) are ignored. " +
                 "By default checks and returns findings; fix=true decodes %20 in paths. " +
                 "root defaults to the git root of the current directory.")]
    public string MdLinks(
        [Description("Repository root (default: git root of the current directory or the current directory).")] string? root = null,
        [Description("Directories to exclude, relative to root.")] string[]? exclude = null,
        [Description("Decode %20 in paths instead of checking.")] bool fix = false,
        [Description("Check only files changed against this base branch (for example dev); check mode only.")] string? changed = null)
    {
        logger.LogInformation("md_links: root={Root}, fix={Fix}, changed={Changed}", root, fix, changed);
        try
        {
            var resolvedRoot = RepoLayout.Resolve(root);
            var excludes = exclude ?? [];
            if (fix)
            {
                var fixedResult = markdown.Fix(resolvedRoot, excludes);
                return Json(new { root = resolvedRoot, fixedFiles = fixedResult.Files });
            }

            IReadOnlySet<string>? changedFiles = null;
            if (changed is not null)
            {
                changedFiles = GitChanges.ChangedFilesAsync(resolvedRoot, changed, CancellationToken.None)
                    .GetAwaiter().GetResult()
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
            }

            var result = markdown.Check(resolvedRoot, excludes, changedFiles);
            return Json(new { root = resolvedRoot, issues = result.Findings.Count, findings = result.Findings });
        }
        catch (Exception exception) when (IsUserError(exception))
        {
            return Error(exception);
        }
    }

    [McpServerTool(Name = "fetch_source")]
    [Description("Download a web page as UTF-8 text: unwrap gzip/deflate, detect the page encoding (BOM, meta charset, " +
                 "language profile), convert HTML to text and save the file. Use it instead of a raw HTTP fetch " +
                 "when the page may be in a legacy encoding.")]
    public string FetchSource(
        [Description("Source URL.")] string url,
        [Description("Output directory (default: current directory).")] string? outDir = null,
        [Description("Output file for the page (overrides outDir).")] string? output = null,
        [Description("Forced input encoding.")] string? charset = null,
        [Description("Forced language profile: cyrillic, japanese, chinese, korean, arabic, hebrew, latin.")] string? profile = null,
        [Description("Save raw bytes (after decompression, no decoding).")] bool raw = false,
        [Description("Keep HTML markup instead of converting to text.")] bool html = false,
        [Description("Request timeout in seconds (default: 60).")] int timeoutSeconds = 60)
    {
        logger.LogInformation("fetch_source: url={Url}, outDir={OutDir}, charset={Charset}", url, outDir, charset);
        try
        {
            var batch = FetchService.Run([url], output, outDir, charset, profile, raw, html, timeoutSeconds);
            if (batch.Error is not null)
                return Error(batch.Error);
            return Json(new { results = batch.Items, exitCode = batch.ExitCode });
        }
        catch (Exception exception) when (IsUserError(exception))
        {
            return Error(exception);
        }
    }

    static string Json<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);

    static string Error(Exception exception) => Error(exception.Message);

    static string Error(string message) => Json(new { error = message });

    static bool IsUserError(Exception exception) =>
        exception is ArgumentException
            or IOException
            or UnauthorizedAccessException
            or InvalidOperationException
            or NotSupportedException
            or TextEncodingException
            or JsonException;
}
