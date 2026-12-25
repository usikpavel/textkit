using TextKit.Cli;
using TUnit.Assertions;
using TUnit.Core;

namespace TextKit.Tests;

public sealed class EolCommandNameCollisionTests
{
    [Test]
    public async Task Path_With_Same_File_Name_Is_Taken()
    {
        var relative = Path.Combine("Tools", "text-eol");
        var path = CommandNameCollision.PathTakenAsCommandName([relative, "-List"], "text-eol");

        await Assert.That(path).IsEqualTo(relative);
    }

    [Test]
    public async Task Absolute_Path_With_Same_File_Name_Is_Taken()
    {
        var directory = Path.Combine(Path.GetTempPath(), "text-eol");

        var path = CommandNameCollision.PathTakenAsCommandName([directory], "text-eol");

        await Assert.That(path).IsEqualTo(directory);
    }

    [Test]
    public async Task Other_Path_Is_Not_Taken()
    {
        var path = CommandNameCollision.PathTakenAsCommandName(["Tools", "-List"], "text-eol");

        await Assert.That(path).IsNull();
    }

    [Test]
    public async Task Name_With_Extension_Is_Not_Taken()
    {
        // System.CommandLine сверяет имя файла без снятия расширения: `text-eol.exe` — обычный путь.
        var path = CommandNameCollision.PathTakenAsCommandName(["text-eol.exe"], "text-eol");

        await Assert.That(path).IsNull();
    }

    [Test]
    public async Task Empty_Arguments_Are_Not_Taken()
    {
        var path = CommandNameCollision.PathTakenAsCommandName([], "text-eol");

        await Assert.That(path).IsNull();
    }
}
