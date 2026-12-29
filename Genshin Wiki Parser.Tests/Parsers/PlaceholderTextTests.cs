using Genshin.Wiki.Parser.Models.Character;
using Genshin.Wiki.Parser.Parsers.Character;
using Genshin.Wiki.Parser.Parsers.Faction;

namespace Genshin.Wiki.Parser.Tests.Parsers;

/// <summary>Seções que a wiki ainda não escreveu trazem só um aviso ou a instrução do modelo da página.</summary>
[TestFixture]
public class PlaceholderTextTests
{
    private static NpcDto ParseNpc(string profile)
        => NpcParser.TryParse("{{Character Infobox\n|type = NPC\n}}\n==Profile==\n" + profile + "\n===Appearance===\n" + profile, "N")!;

    [TestCase("''(To be added.)''")]
    [TestCase("(to be added)")]
    [TestCase("To be added.")]
    [TestCase("(To be added.) -->")]
    [TestCase("| (To be added.)")]
    [TestCase("-->")]
    [TestCase("Detailed story/lore information goes here. (To be added.)")]
    [TestCase("Detailed story/lore information goes here -->")]
    [TestCase("Keep appearance section short and concise. Limit to 2 paragraphs with 3-4 sentences each. (To be added.) -->")]
    [TestCase("Keep the appearance section short and concise, limiting it to 2 paragraphs with 3-4 sentences each (To be added)-->")]
    public void Should_OmitSection_When_ItHasOnlyPlaceholder(string text)
    {
        NpcDto npc = ParseNpc(text);

        Assert.That((npc.Profile, npc.Appearance), Is.EqualTo(((string?)null, (string?)null)));
    }

    [TestCase("Same model as a Whelp.\n\n''(To be added.)''", "Same model as a Whelp.")]
    [TestCase("Detailed story/lore information goes here Yasuda retired.", "Yasuda retired.")]
    [TestCase("Some materials need to be added on.", "Some materials need to be added on.")]
    public void Should_KeepRealText_When_PlaceholderIsNextToIt(string text, string expected)
    {
        NpcDto npc = ParseNpc(text);

        Assert.That((npc.Profile, npc.Appearance), Is.EqualTo((expected, expected)));
    }

    [Test]
    public void Should_OmitPlaceholder_When_ReadingLoreAndFaction()
    {
        LoreDto? lore = LoreParser.TryParse("==Personality==\nto be added\n==Appearance==\nTall.", "Xianyun/Profile");

        Assert.That((lore!.Personality, lore.Appearance), Is.EqualTo(((string?)null, "Tall.")));
        Assert.That(FactionParser.TryParse("{{Faction Infobox\n|region = R\n}}\n==History==\n(to be added)", "F")!.History, Is.Null);
    }
}
