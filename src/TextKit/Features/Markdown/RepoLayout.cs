namespace TextKit.Features.Markdown;

/// <summary>
/// Корень для проверки: явный `--root`, иначе корень git от текущего каталога, иначе текущий каталог.
/// </summary>
internal static class RepoLayout
{
    public static string Resolve(string? requested)
    {
        if (!string.IsNullOrWhiteSpace(requested))
        {
            var full = Path.GetFullPath(requested);
            if (!Directory.Exists(full))
                throw new InvalidOperationException("Directory not found: " + full);
            return full;
        }

        var current = Path.GetFullPath(Directory.GetCurrentDirectory());
        return FindGitRoot(current) ?? current;
    }

    static string? FindGitRoot(string start)
    {
        var directory = new DirectoryInfo(start);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, ".git"))
                || File.Exists(Path.Combine(directory.FullName, ".git")))
                return directory.FullName;
            directory = directory.Parent;
        }

        return null;
    }
}
