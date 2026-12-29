using Genshin.Wiki.Parser.Services.Sink;

namespace Genshin.Wiki.Parser.Tests.Sink;

/// <summary>Partes de uma execução anterior, maior que a atual, não podem se misturar às novas.</summary>
[TestFixture]
public class StaleFileCleanerTests
{
    private string _outDir = null!;

    [SetUp]
    public void SetUp() => _outDir = Directory.CreateTempSubdirectory("wikiaparser-stale-").FullName;

    [TearDown]
    public void TearDown() => Directory.Delete(_outDir, recursive: true);

    private void CreateFiles(params string[] names)
    {
        foreach (string name in names) File.WriteAllText(Path.Combine(_outDir, name), "[]");
    }

    private string[] RemainingFiles()
        => Directory.GetFiles(_outDir).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal).ToArray();

    [Test]
    public void Should_RemoveOnlyLeftoverParts_When_NewOutputHasFewerFiles()
    {
        CreateFiles("quest_01.txt", "quest_02.txt", "quest_03.txt", "quest_10.txt", "quest_100.txt");

        StaleFiles result = StaleFileCleaner.Remove(_outDir, "quest", "txt", filesWritten: 2);

        Assert.That(result.Removed, Is.EqualTo(new[] { "quest_03.txt", "quest_10.txt", "quest_100.txt" }));
        Assert.That(result.Failed, Is.Empty);
        Assert.That(RemainingFiles(), Is.EqualTo(new[] { "quest_01.txt", "quest_02.txt" }));
    }

    [Test]
    public void Should_KeepOtherFiles_When_NameIsNotAnExportedPart()
    {
        string[] others = ["my_quest_09.txt", "notes.txt", "npcs_09.txt", "quest_09.json", "quest_09.txt.bak", "quest_9.txt", "quest_final.txt"];
        CreateFiles(others);

        StaleFiles result = StaleFileCleaner.Remove(_outDir, "quest", "txt", filesWritten: 1);

        Assert.That(result.Removed, Is.Empty);
        Assert.That(RemainingFiles(), Is.EqualTo(others));
    }

    [Test]
    public void Should_KeepEverything_When_TypeWasNotExported()
    {
        CreateFiles("quest_01.txt", "quest_02.txt");

        StaleFiles result = StaleFileCleaner.Remove(_outDir, "quest", "txt", filesWritten: 0);

        Assert.That(result.Removed, Is.Empty);
        Assert.That(RemainingFiles(), Has.Length.EqualTo(2));
    }
}
