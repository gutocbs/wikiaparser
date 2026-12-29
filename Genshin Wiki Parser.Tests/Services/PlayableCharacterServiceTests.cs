using Genshin.Wiki.Parser.Models.Character;
using Genshin.Wiki.Parser.Models.XML;
using Genshin.Wiki.Parser.Services;
using Genshin.Wiki.Parser.Tests.Support;

namespace Genshin.Wiki.Parser.Tests.Services;

/// <summary>Quais páginas geram personagem e como as partes são associadas, em qualquer ordem de leitura.</summary>
[TestFixture]
public class PlayableCharacterServiceTests
{
    private PlayableCharacterService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _service = new PlayableCharacterService();
    }

    private static string Character(string name, string type = "Playable", string? namecard = null)
        => "{{Character Tabs}}\n{{Character Infobox\n|name = " + name + "\n|type = " + type
           + (namecard is null ? "" : "\n|namecard = " + namecard) + "\n}}\n'''" + name + "''' is here.";

    private static string Namecard(string group = "Character Namecards")
        => "{{Item Infobox\n|id = 1\n|type = Namecard\n|group = " + group
           + "\n|description = Card.\n}}\nIt is a [[Namecard]] obtained by friendship.";

    private const string Lore = "{{Character Tabs}}\n==Personality==\nCheerful.";

    // Processa as duas páginas, com o personagem primeiro ou por último, e devolve o personagem
    private PlayableCharacterDto SetBoth(Page character, Page part, bool characterFirst)
    {
        foreach (Page page in characterFirst ? new[] { character, part } : new[] { part, character })
            TestPages.Set(_service, page);
        return (PlayableCharacterDto)character.About!;
    }

    [Test]
    public void Should_ParseCharacter_When_TabsMarkerHasNoSpace()
    {
        Page page = TestPages.Create("Amber", Character("Amber").Replace("{{Character Tabs}}", "{{CharacterTabs}}"));

        Assert.That(TestPages.Set(_service, page), Is.True);
        Assert.That(page.About, Is.InstanceOf<PlayableCharacterDto>());
    }

    [Test]
    public void Should_NotParseCharacter_When_TypeIsNpc()
    {
        Page page = TestPages.Create("Paimon", Character("Paimon", "Quest NPC"));

        Assert.That(TestPages.Set(_service, page), Is.False);
        Assert.That(page.About, Is.Null);
    }

    [Test]
    public void Should_NotParseCharacter_When_TitleIsSubpage()
    {
        Page page = TestPages.Create("Amber/Other", Character("Amber"));

        TestPages.Set(_service, page);

        Assert.That(page.About, Is.Null);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Should_AttachLore_When_PageIsProfile(bool characterFirst)
    {
        PlayableCharacterDto amber = SetBoth(TestPages.Create("Amber", Character("Amber")),
            TestPages.Create("Amber/Profile", Lore), characterFirst);

        Assert.That(amber.Lore?.Personality, Is.EqualTo("Cheerful."));
        Assert.That(amber.Lore?.Character, Is.EqualTo("Amber"));
    }

    [Test]
    public void Should_KeepLore_When_RedirectComesLater()
    {
        PlayableCharacterDto amber = SetBoth(TestPages.Create("Amber", Character("Amber")),
            TestPages.Create("Amber/Profile", Lore), characterFirst: true);

        bool consumed = TestPages.Set(_service, TestPages.Create("Amber/Lore", "#REDIRECT [[Amber/Profile]]\n{{Character Tabs}}"));

        Assert.That(consumed, Is.False);
        Assert.That(amber.Lore?.Personality, Is.EqualTo("Cheerful."));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Should_AttachNamecardAndKeepItem_When_PageHasNoTabs(bool characterFirst)
    {
        Page namecard = TestPages.Create("Amber: Outrider", Namecard());
        PlayableCharacterDto amber = SetBoth(TestPages.Create("Amber", Character("Amber")), namecard, characterFirst);

        Assert.That(amber.Namecard?.Title, Is.EqualTo("Outrider"));
        Assert.That(TestPages.Set(_service, namecard), Is.False, "a página também precisa chegar ao parser de itens");
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Should_AttachNamecard_When_TitleUsesNickname(bool characterFirst)
    {
        PlayableCharacterDto tartaglia = SetBoth(
            TestPages.Create("Tartaglia", Character("Tartaglia", namecard: "Childe: Foul Legacy")),
            TestPages.Create("Childe: Foul Legacy", Namecard()), characterFirst);

        Assert.That(tartaglia.Namecard?.Title, Is.EqualTo("Foul Legacy"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Should_PreferNamecardField_When_PrefixAlsoMatches(bool characterFirst)
    {
        PlayableCharacterDto amber = SetBoth(TestPages.Create("Amber", Character("Amber", namecard: "Amber: B")),
            TestPages.Create("Amber: A", Namecard()), characterFirst);

        Assert.That(amber.Namecard, Is.Null);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Should_UsePrefix_When_NamecardFieldHasOnlyComment(bool characterFirst)
    {
        PlayableCharacterDto amber = SetBoth(
            TestPages.Create("Amber", Character("Amber", namecard: "<!--Name of Namecard-->")),
            TestPages.Create("Amber: Outrider", Namecard()), characterFirst);

        Assert.That(amber.Namecard?.Title, Is.EqualTo("Outrider"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Should_IgnoreNamecard_When_GroupIsNotCharacter(bool characterFirst)
    {
        PlayableCharacterDto amber = SetBoth(TestPages.Create("Amber", Character("Amber")),
            TestPages.Create("Amber: Trial", Namecard("Achievement Namecards")), characterFirst);

        Assert.That(amber.Namecard, Is.Null);
    }
}
