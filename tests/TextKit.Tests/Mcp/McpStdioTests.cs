using ModelContextProtocol.Client;
using TUnit.Assertions;
using TUnit.Core;

namespace TextKit.Tests;

/// <summary>The stdio MCP server starts from the tool executable and answers the tool list.</summary>
public sealed class McpStdioTests
{
    [Test]
    public async Task Lists_Tools_Over_Stdio()
    {
        var executable = Path.Combine(
            AppContext.BaseDirectory,
            OperatingSystem.IsWindows() ? "textkit.exe" : "textkit");
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Command = executable,
            Arguments = ["mcp"],
            Name = "textkit-test",
        });
        await using var client = await McpClient.CreateAsync(transport);
        var names = (await client.ListToolsAsync()).Select(tool => tool.Name).ToArray();

        await Assert.That(names).Contains("text_eol");
        await Assert.That(names).Contains("text_bom");
        await Assert.That(names).Contains("text_decode");
        await Assert.That(names).Contains("text_suspect");
        await Assert.That(names).Contains("md_links");
        await Assert.That(names).Contains("fetch_source");
    }
}
