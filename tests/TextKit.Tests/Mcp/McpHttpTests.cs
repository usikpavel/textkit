using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using TUnit.Assertions;
using TUnit.Core;
using TextKit.Features.Mcp;

namespace TextKit.Tests;

/// <summary>The HTTP MCP endpoint exposes the text tools; the Windows-only `run` is not among them.</summary>
public sealed class McpHttpTests
{
    [Test]
    public async Task Lists_Text_Tools_Over_Http()
    {
        var app = McpCommands.BuildHttp(0);
        await app.StartAsync();
        try
        {
            var address = app.Services
                .GetRequiredService<IServer>()
                .Features.Get<IServerAddressesFeature>()!
                .Addresses.First();
            var transport = new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = new Uri(address + "/mcp"),
            });
            await using var client = await McpClient.CreateAsync(transport);
            var names = (await client.ListToolsAsync()).Select(tool => tool.Name).ToArray();

            await Assert.That(names).Contains("text_eol");
            await Assert.That(names).Contains("text_bom");
            await Assert.That(names).Contains("text_decode");
            await Assert.That(names).Contains("text_suspect");
            await Assert.That(names).Contains("md_links");
            await Assert.That(names).Contains("fetch_source");
            await Assert.That(names).DoesNotContain("run");
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }
}
