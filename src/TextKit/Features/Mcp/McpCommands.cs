using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using TextKit.Cli;

namespace TextKit.Features.Mcp;

/// <summary>
/// MCP-сервер TextKit: stdio (клиент запускает процесс) или HTTP на loopback
/// (`--http`, endpoint `/mcp`, streamable HTTP). Инструменты — те же возможности, что у команд CLI.
/// </summary>
public static class McpCommands
{
    public const int DefaultHttpPort = 9184;

    public static async Task<int> RunAsync()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Debug);
        builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
        builder.Services.AddTextKitFeatures();
        builder.Services
            .AddMcpServer(options => options.ServerInfo = ServerInfo())
            .WithStdioServerTransport()
            .WithTools<TextKitTools>();

        var app = builder.Build();
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("textkit")
            .LogInformation("textkit mcp: stdio");
        await app.RunAsync();
        return 0;
    }

    public static async Task<int> RunHttpAsync(int port)
    {
        var app = BuildHttp(port);
        app.Logger.LogInformation("textkit mcp: http://127.0.0.1:{Port}/mcp", port);
        await app.RunAsync();
        return 0;
    }

    /// <summary>HTTP MCP app on loopback; `port = 0` picks a free port (tests).</summary>
    public static WebApplication BuildHttp(int port)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = AppContext.BaseDirectory,
            EnvironmentName = Environments.Production,
        });
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Information);
        builder.Logging.AddConsole();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, port));

        builder.Services.AddTextKitFeatures();
        builder.Services
            .AddMcpServer(options => options.ServerInfo = ServerInfo())
            .WithHttpTransport()
            .WithTools<TextKitTools>();

        var app = builder.Build();
        app.MapMcp("/mcp");
        return app;
    }

    static Implementation ServerInfo() => new()
    {
        Name = "textkit",
        Version = typeof(McpCommands).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "0.0.0",
    };
}
