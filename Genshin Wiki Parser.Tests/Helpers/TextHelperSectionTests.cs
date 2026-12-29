using Genshin.Wiki.Parser.Helpers;

namespace Genshin.Wiki.Parser.Tests.Helpers;

/// <summary>Extração de seções sem limpeza, usada quando o conteúdo ainda precisa ser interpretado.</summary>
[TestFixture]
public class TextHelperSectionTests
{
    private const string Sections = "==History==\n===Background===\nOld {{Color|x}}.\n===Present===\nNew.\n==Trivia==\nT";

    [Test]
    public void Should_KeepSubsectionsAndMarkup_When_ExtractingRawSection()
        => Assert.That(TextHelper.ExtractRawSection(Sections, "History")!.Trim(),
            Is.EqualTo("===Background===\nOld {{Color|x}}.\n===Present===\nNew."));

    [Test]
    public void Should_StopAtSameLevel_When_ExtractingRawSubsection()
        => Assert.That(TextHelper.ExtractRawSection(Sections, "Background")!.Trim(), Is.EqualTo("Old {{Color|x}}."));

    [Test]
    public void Should_ReadToEnd_When_RawSectionIsTheLast()
        => Assert.That(TextHelper.ExtractRawSection(Sections, "Trivia")!.Trim(), Is.EqualTo("T"));

    [Test]
    public void Should_ReturnNull_When_RawSectionDoesNotExist()
        => Assert.That(TextHelper.ExtractRawSection(Sections, "Missing"), Is.Null);
}
