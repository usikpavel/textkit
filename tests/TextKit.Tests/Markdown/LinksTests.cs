using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Assertions;
using TUnit.Core;
using TextKit.Features.Markdown;

namespace TextKit.Tests;

/// <summary>`links check`: список исключений — параметр, а не соглашение харнесса.</summary>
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
}
