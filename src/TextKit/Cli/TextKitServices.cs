using Microsoft.Extensions.DependencyInjection;
using TextKit.Features.Conversion;
using TextKit.Features.LineEndings;
using TextKit.Features.Markdown;

namespace TextKit.Cli;

/// <summary>Сервисы TextKit: общие для CLI и MCP-сервера.</summary>
public static class TextKitServices
{
    public static IServiceCollection AddTextKitFeatures(this IServiceCollection services)
    {
        services.AddSingleton<LineEndingNormalizer>();
        services.AddSingleton<BomConverter>();
        services.AddSingleton<MarkdownTools>();
        return services;
    }
}
