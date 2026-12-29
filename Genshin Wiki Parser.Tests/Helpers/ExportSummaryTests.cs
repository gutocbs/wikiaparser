using Genshin.Wiki.Parser.Helpers;
using Genshin.Wiki.Parser.Models.Parse;

namespace Genshin.Wiki.Parser.Tests.Helpers;

[TestFixture]
public class ExportSummaryTests
{
    private static (string Output, string Error) Print(ExportReport report)
    {
        using StringWriter output = new StringWriter { NewLine = "\n" };
        using StringWriter error = new StringWriter { NewLine = "\n" };
        ExportSummary.Print(report, output, error);
        return (output.ToString(), error.ToString());
    }

    private static readonly TypeCount[] Types = [new("playableCharacters", 127), new("npcs", 4778)];
    private static readonly CharacterPartCount[] Parts = [new("Lore", 126, 0), new("VoiceOvers", 124, 1)];

    [Test]
    public void Should_PrintCounts_When_ExportFinishes()
    {
        (string output, string error) = Print(new ExportReport(52018, 15000, 127, Types, Parts));

        Assert.That(output, Is.EqualTo("""
            ---- Export summary ----
            pages: read = 52018, exported = 15000
            playableCharacters = 127
            npcs = 4778
            character parts: Lore = 126, VoiceOvers = 124
            parts without character: Lore = 0, VoiceOvers = 1

            """.ReplaceLineEndings("\n")));
        Assert.That(error, Is.Empty);
    }

    [Test]
    public void Should_WarnOnError_When_TypeHasNoItems()
    {
        (_, string error) = Print(new ExportReport(1, 1, 127, [.. Types, new TypeCount("weapons", 0)], Parts));

        Assert.That(error, Is.EqualTo("WARNING: no items exported for 'weapons'. The wiki format may have changed.\n"));
    }

    [Test]
    public void Should_WarnOnError_When_NoCharacterHasPart()
    {
        (_, string error) = Print(new ExportReport(1, 1, 127, Types, [new CharacterPartCount("Lore", 0, 126)]));

        Assert.That(error, Is.EqualTo("WARNING: no character has 'Lore'. The wiki format may have changed.\n"));
    }

    [Test]
    public void Should_ListOldFiles_When_TheyWereRemovedOrCouldNotBe()
    {
        ExportReport report = new ExportReport(1, 1, 0, [new TypeCount("npcs", 1)], [])
        {
            OldFilesRemoved = ["npcs_02.txt", "npcs_03.txt"],
            OldFilesNotRemoved = ["npcs_04.txt"],
        };

        (string output, string error) = Print(report);

        Assert.That(output, Does.EndWith("old files removed: npcs_02.txt, npcs_03.txt\n"));
        Assert.That(error, Is.EqualTo("WARNING: old files could not be removed: npcs_04.txt. They belong to a previous run.\n"));
    }

    [Test]
    public void Should_NotWarnAboutParts_When_ThereAreNoCharacters()
    {
        (_, string error) = Print(new ExportReport(1, 1, 0, [new TypeCount("npcs", 1)], [new CharacterPartCount("Lore", 0, 0)]));

        Assert.That(error, Is.Empty);
    }
}
