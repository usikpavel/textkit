using System.CommandLine;

namespace TextKit.Features.Mcp;

/// <summary>`mcp`: MCP server over stdio (default) or HTTP on loopback (`--http`).</summary>
public static class McpCli
{
    public static Command Build()
    {
        var httpOption = new Option<bool>("--http")
        {
            Description = "Serve over HTTP on 127.0.0.1 instead of stdio (endpoint /mcp).",
        };
        var portOption = new Option<int>("--port")
        {
            Description = $"HTTP port on 127.0.0.1 (default {McpCommands.DefaultHttpPort}).",
            DefaultValueFactory = _ => McpCommands.DefaultHttpPort,
        };

        var command = new Command("mcp", "MCP server: text tools for an agent (stdio by default, --http for streamable HTTP)");
        command.Options.Add(httpOption);
        command.Options.Add(portOption);
        command.SetAction(parse => parse.GetValue(httpOption)
            ? McpCommands.RunHttpAsync(parse.GetValue(portOption)).GetAwaiter().GetResult()
            : McpCommands.RunAsync().GetAwaiter().GetResult());
        return command;
    }
}
