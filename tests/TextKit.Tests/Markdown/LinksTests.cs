using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Assertions;
using TUnit.Core;
using TextKit.Features.Markdown;

namespace TextKit.Tests;

/// <summary>`links check`: исключения — параметр, а не соглашение харнесса; огороженные блоки кода не проверяются.</summary>
public sealed class LinksTests
{
    [Test]
    public async Task Excluded_Directory_Is_Not_Checked()
    {
        using var temp = new TempDirectory();
        var directory = Path.Combine(temp.Path, "docs", "ignored");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "broken.md"), "[x](missing.md)\n");
        var tools = new MarkdownTools(NullLogger<MarkdownTools>.Instance);

        var without = tools.Check(temp.Path, []).Findings.Count;
        var with = tools.Check(temp.Path, ["docs/ignored"]).Findings.Count;

        await Assert.That(without).IsEqualTo(1);
        await Assert.That(with).IsEqualTo(0);
    }

    [Test]
    [NotInParallel]
    public async Task Default_Root_Is_Current_Directory_Without_Agents_Md()
    {
        using var temp = new TempDirectory();
        var previous = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(temp.Path);
            var root = RepoLayout.Resolve(null);

            await Assert.That(root).IsEqualTo(Path.GetFullPath(temp.Path));
        }
        finally
        {
            Directory.SetCurrentDirectory(previous);
        }
    }

    [Test]
    public async Task Link_Inside_Fenced_Block_Is_Not_Checked()
    {
        using var temp = new TempDirectory();
        File.WriteAllText(Path.Combine(temp.Path, "doc.md"), """
            # Doc

            ```text
            - [Title](file.md) — example
            ```
            """);
        var findings = new MarkdownTools(NullLogger<MarkdownTools>.Instance).Check(temp.Path, []).Findings;

        await Assert.That(findings.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Link_Outside_Fenced_Block_Is_Still_Checked()
    {
        using var temp = new TempDirectory();
        File.WriteAllText(Path.Combine(temp.Path, "doc.md"), """
            ```text
            [inside](missing-inside.md)
            ```

            [outside](missing-outside.md)
            """);
        var findings = new MarkdownTools(NullLogger<MarkdownTools>.Instance).Check(temp.Path, []).Findings;

        await Assert.That(findings.Count).IsEqualTo(1);
        await Assert.That(findings[0].Target).IsEqualTo("missing-outside.md");
    }

    [Test]
    public async Task Tilde_And_Unlabelled_Fences_Are_Skipped()
    {
        using var temp = new TempDirectory();
        File.WriteAllText(Path.Combine(temp.Path, "doc.md"), """
            ~~~
            [tilde](tilde.md)
            ~~~

            ```
            [plain](plain.md)
            ```
            """);
        var findings = new MarkdownTools(NullLogger<MarkdownTools>.Instance).Check(temp.Path, []).Findings;

        await Assert.That(findings.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Inner_Fence_Does_Not_Close_Outer_Fence()
    {
        using var temp = new TempDirectory();
        File.WriteAllText(Path.Combine(temp.Path, "doc.md"), """
            ````text
            - [Точные имена](feedback-naming.md)

            ```markdown
            [Title](inner.md)
            ```

            - [Title](file.md) — one-line hook
            ````
            """);
        var findings = new MarkdownTools(NullLogger<MarkdownTools>.Instance).Check(temp.Path, []).Findings;

        await Assert.That(findings.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Unclosed_Fence_Hides_Links_Until_End_Of_File()
    {
        using var temp = new TempDirectory();
        File.WriteAllText(Path.Combine(temp.Path, "doc.md"), """
            ```text
            [x](missing.md)
            """);
        var findings = new MarkdownTools(NullLogger<MarkdownTools>.Instance).Check(temp.Path, []).Findings;

        await Assert.That(findings.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Percent20_Inside_Fenced_Block_Is_Not_Checked_Or_Fixed()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "doc.md");
        File.WriteAllText(path, """
            ```text
            Docs/A%20B.md
            ```

            Docs/C%20D.md
            """);
        var tools = new MarkdownTools(NullLogger<MarkdownTools>.Instance);

        var findings = tools.Check(temp.Path, []).Findings;
        var fixedFiles = tools.Fix(temp.Path, []).Files;

        await Assert.That(findings.Count).IsEqualTo(1);
        await Assert.That(findings[0].Target).IsEqualTo("Docs/C%20D.md");
        await Assert.That(fixedFiles).Contains("doc.md");
        var text = File.ReadAllText(path);
        await Assert.That(text).Contains("Docs/A%20B.md");
        await Assert.That(text).Contains("Docs/C D.md");
    }
}
