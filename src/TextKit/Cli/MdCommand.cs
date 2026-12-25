using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using TextKit.Features.Markdown;
using TextKit.Common;

namespace TextKit.Cli;

/// <summary>md: markdown documentation — links (relative links and %20).</summary>
internal static class MdCommand
{
    public static Command Build(IServiceProvider services)
    {
        var command = new Command("md", "markdown documentation: links (relative links and %20)");
        command.Subcommands.Add(Links(services));
        return command;
    }

    static Command Links(IServiceProvider services)
    {
        var rootOption = new Option<string>("--root")
        {
            Description = "Repository root (default: git root or current directory).",
        };
        var excludeOption = new Option<string[]>("--exclude")
        {
            Description = "Directory to exclude, relative to root (repeatable).",
            Arity = ArgumentArity.ZeroOrMore,
        };
        var changedOption = new Option<string?>("--changed")
        {
            Description = "Check only files changed against the base branch (for example dev).",
        };

        var check = new Command("check", "Find broken relative links to .md and %20 in paths");
        check.Options.Add(rootOption);
        check.Options.Add(excludeOption);
        check.Options.Add(changedOption);
        LogOptions.Add(check);
        check.SetAction(parse =>
        {
            var root = RepoLayout.Resolve(parse.GetValue(rootOption));
            try
            {
                var changed = parse.GetValue(changedOption) is { } baseBranch
                    ? GitChanges.ChangedFilesAsync(root, baseBranch, CancellationToken.None).GetAwaiter().GetResult()
                        .ToHashSet(StringComparer.OrdinalIgnoreCase)
                    : null;

                var result = services.GetRequiredService<MarkdownTools>().Check(
                    root, parse.GetValue(excludeOption) ?? [], changed);
                return result.Findings.Count == 0 ? 0 : 1;
            }
            catch (TextEncodingException exception)
            {
                Console.Error.WriteLine(exception.Message);
                return 1;
            }
        });

        var fix = new Command("fix", "Decode %20 in paths (real URLs are not touched)");
        fix.Options.Add(rootOption);
        fix.Options.Add(excludeOption);
        LogOptions.Add(fix);
        fix.SetAction(parse =>
        {
            var root = RepoLayout.Resolve(parse.GetValue(rootOption));
            try
            {
                services.GetRequiredService<MarkdownTools>().Fix(root, parse.GetValue(excludeOption) ?? []);
                return 0;
            }
            catch (TextEncodingException exception)
            {
                Console.Error.WriteLine(exception.Message);
                return 1;
            }
        });

        var links = new Command("links", "Markdown links: relative links and path encoding");
        links.Subcommands.Add(check);
        links.Subcommands.Add(fix);
        return links;
    }
}
