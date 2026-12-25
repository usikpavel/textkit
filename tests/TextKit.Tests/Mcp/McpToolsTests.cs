using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Assertions;
using TUnit.Core;
using TextKit.Common;
using TextKit.Features.Conversion;
using TextKit.Features.LineEndings;
using TextKit.Features.Markdown;
using TextKit.Features.Mcp;

namespace TextKit.Tests;

/// <summary>MCP tools call the same features as the CLI and return JSON with paths and results.</summary>
public sealed class McpToolsTests
{
    static TextKitTools CreateTools() => new(
        new LineEndingNormalizer(),
        new BomConverter(),
        new MarkdownTools(NullLogger<MarkdownTools>.Instance),
        NullLogger<TextKitTools>.Instance);

    [Test]
    public async Task Eol_Check_Reports_And_Does_Not_Write()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "a.txt");
        File.WriteAllBytes(path, "one\r\ntwo\r\n"u8.ToArray());
        var tools = CreateTools();

        var check = Parse(tools.Eol(path, "lf", check: true));
        var afterCheck = File.ReadAllBytes(path);
        var convert = Parse(tools.Eol(path, "lf"));

        await Assert.That(check.GetProperty("changed").GetInt32()).IsEqualTo(1);
        await Assert.That(check.GetProperty("files")[0].GetString()).IsEqualTo(path);
        await Assert.That(afterCheck.Contains((byte)'\r')).IsTrue();
        await Assert.That(convert.GetProperty("changed").GetInt32()).IsEqualTo(1);
        await Assert.That(File.ReadAllBytes(path).Contains((byte)'\r')).IsFalse();
    }

    [Test]
    public async Task Bom_Converts_And_Check_Reports_Without_Writing()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "a.ps1");
        File.WriteAllText(path, "Write-Host 'Привет'\n", new UTF8Encoding(false));
        var tools = CreateTools();

        var check = Parse(tools.Bom(path, check: true));
        var afterCheck = File.ReadAllBytes(path);
        var convert = Parse(tools.Bom(path));
        var afterConvert = File.ReadAllBytes(path);

        await Assert.That(check.GetProperty("violations").GetInt32()).IsEqualTo(1);
        await Assert.That(check.GetProperty("files")[0].GetProperty("status").GetString()).IsEqualTo("WouldConvert");
        await Assert.That(afterCheck[0]).IsEqualTo((byte)'W');
        await Assert.That(convert.GetProperty("violations").GetInt32()).IsEqualTo(0);
        await Assert.That(convert.GetProperty("files")[0].GetProperty("status").GetString()).IsEqualTo("Converted");
        await Assert.That(afterConvert[0]).IsEqualTo((byte)0xEF);
    }

    [Test]
    public async Task Decode_Writes_Utf8_File_To_OutDir()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "broken.txt");
        File.WriteAllBytes(path, Encoding.GetEncoding(1251).GetBytes("Привет"));
        var outDir = Path.Combine(temp.Path, "out");

        var result = Parse(CreateTools().Decode(path, "cp1251", null, outDir));

        var output = result.GetProperty("output").GetString()!;
        await Assert.That(result.GetProperty("encoding").GetString()).IsEqualTo("cp1251");
        await Assert.That(output).IsEqualTo(Path.Combine(outDir, "stdout.txt"));
        await Assert.That(await File.ReadAllTextAsync(output, Encoding.UTF8)).IsEqualTo("Привет");
    }

    [Test]
    public async Task Suspect_Returns_Lines_With_Broken_Encoding()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "stdout.txt");
        File.WriteAllText(path, "чистая строка\nСообщение\uFFFD сбито\n", new UTF8Encoding(false));
        var outDir = Path.Combine(temp.Path, "out");

        var result = Parse(CreateTools().Suspect(path, null, outDir));

        await Assert.That(result.GetProperty("encoding").GetString()).IsEqualTo("utf8");
        await Assert.That(result.GetProperty("suspects").GetArrayLength()).IsEqualTo(1);
        await Assert.That(result.GetProperty("suspects")[0].GetString()).Contains("Сообщение");
        await Assert.That(File.Exists(Path.Combine(outDir, "suspect.txt"))).IsTrue();
    }

    [Test]
    public async Task MdLinks_Checks_And_Fixes_Percent20()
    {
        using var temp = new TempDirectory();
        var docs = Path.Combine(temp.Path, "docs");
        Directory.CreateDirectory(docs);
        File.WriteAllText(Path.Combine(docs, "target.md"), "# target\n", new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(docs, "target copy.md"), "# copy\n", new UTF8Encoding(false));
        File.WriteAllText(
            Path.Combine(temp.Path, "index.md"),
            "[ok](docs/target.md) [bad](missing.md) [space](docs/target%20copy.md)\n",
            new UTF8Encoding(false));
        var tools = CreateTools();

        var check = Parse(tools.MdLinks(temp.Path, exclude: null));
        var fix = Parse(tools.MdLinks(temp.Path, fix: true));
        var afterFix = Parse(tools.MdLinks(temp.Path, exclude: null));

        await Assert.That(check.GetProperty("issues").GetInt32()).IsEqualTo(3);
        await Assert.That(fix.GetProperty("fixedFiles").GetArrayLength()).IsEqualTo(1);
        await Assert.That(File.ReadAllText(Path.Combine(temp.Path, "index.md"), Encoding.UTF8)).Contains("docs/target copy.md");
        await Assert.That(afterFix.GetProperty("issues").GetInt32()).IsEqualTo(1);
    }

    [Test]
    public async Task MdLinks_Exclude_Skips_Directory()
    {
        using var temp = new TempDirectory();
        var ignored = Path.Combine(temp.Path, "docs", "ignored");
        Directory.CreateDirectory(ignored);
        File.WriteAllText(Path.Combine(ignored, "broken.md"), "[x](missing.md)\n", new UTF8Encoding(false));
        var tools = CreateTools();

        var all = Parse(tools.MdLinks(temp.Path, exclude: null));
        var excluded = Parse(tools.MdLinks(temp.Path, exclude: ["docs/ignored"]));

        await Assert.That(all.GetProperty("issues").GetInt32()).IsEqualTo(1);
        await Assert.That(all.GetProperty("findings")[0].GetProperty("kind").GetString()).IsEqualTo("broken-link");
        await Assert.That(excluded.GetProperty("issues").GetInt32()).IsEqualTo(0);
    }

    [Test]
    public async Task FetchSource_Rejects_Out_With_OutDir()
    {
        var result = Parse(CreateTools().FetchSource(
            "https://example.com/page",
            outDir: Path.GetTempPath(),
            output: Path.Combine(Path.GetTempPath(), "page.txt")));

        await Assert.That(result.GetProperty("error").GetString()).Contains("--out and --out-dir");
    }

    static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
