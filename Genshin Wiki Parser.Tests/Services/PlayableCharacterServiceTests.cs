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

    [TestCase("Amber/Lore", "Amber/Profile")]
    [TestCase("Amber/Profile", "Amber/Lore")]
    public void Should_PreferProfile_When_LorePageAlsoHasContent(string first, string second)
    {
        Page amber = TestPages.Create("Amber", Character("Amber"));
        TestPages.Set(_service, amber);

        foreach (string title in new[] { first, second })
            TestPages.Set(_service, TestPages.Create(title, "{{Character Tabs}}\n==Personality==\nFrom " + title + "."));

        Assert.That(((PlayableCharacterDto)amber.About!).Lore?.Personality, Is.EqualTo("From Amber/Profile."));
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

    private const string Storyline = "{{Character Tabs}}\n{{Character Infobox\n|name = Zhongli\n|type = Quest NPC\n}}\n==Profile==\n===Personality===\nCalm.\n===Appearance===\nTall.\n==History==\nOld god.";

    // As seis ordens possíveis entre personagem (0), perfil (1) e Storyline (2)
    private static readonly int[][] PageOrders = [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];

    [TestCaseSource(nameof(PageOrders))]
    public void Should_FillOnlyMissingLore_When_StorylineExists(int first, int second, int third)
    {
        Page[] pages =
        [
            TestPages.Create("Zhongli", Character("Zhongli")),
            TestPages.Create("Zhongli/Profile", Lore),
            TestPages.Create("Zhongli/Storyline", Storyline),
        ];

        foreach (int index in new[] { first, second, third }) TestPages.Set(_service, pages[index]);

        PlayableCharacterDto zhongli = (PlayableCharacterDto)pages[0].About!;
        Assert.That(zhongli.Lore?.Personality, Is.EqualTo("Cheerful."), "o perfil prevalece");
        Assert.That(zhongli.Lore?.Appearance, Is.EqualTo("Tall."), "o que falta vem de Storyline");
        Assert.That(zhongli.History, Is.EqualTo("Old god."));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Should_CreateLore_When_OnlyStorylineExists(bool characterFirst)
    {
        PlayableCharacterDto zhongli = SetBoth(TestPages.Create("Zhongli", Character("Zhongli")),
            TestPages.Create("Zhongli/Storyline", Storyline), characterFirst);

        Assert.That(zhongli.Lore?.Personality, Is.EqualTo("Calm."));
        Assert.That(zhongli.Lore?.Appearance, Is.EqualTo("Tall."));
        Assert.That(zhongli.Lore?.Character, Is.EqualTo("Zhongli"));
    }

    [TestCase(Storyline)]
    [TestCase("{{Character Tabs}}\n{{Character Infobox\n|type = Quest NPC\n}}\n==Trivia==\nT")]
    public void Should_ConsumePage_When_StorylineHasNpcInfobox(string text)
    {
        Page page = TestPages.Create("Zhongli/Storyline", text);

        Assert.That(TestPages.Set(_service, page), Is.True);
        Assert.That(page.About, Is.Null);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Should_AttachCompanionAndKeepFurnishing_When_PageIsCompanion(bool characterFirst)
    {
        Page companion = TestPages.Create("Amber/Companion",
            "{{Character Tabs}}\n{{Furnishing Infobox\n|category = Companion\n}}\n==Idle Quotes==\n{{Dialogue Start}}\n:{{DIcon|Idle}} Hey!\n{{Dialogue End}}");

        PlayableCharacterDto amber = SetBoth(TestPages.Create("Amber", Character("Amber")), companion, characterFirst);

        Assert.That(amber.Companion?.IdleQuotes?.Single().Text, Is.EqualTo("Hey!"));
        Assert.That(TestPages.Set(_service, companion), Is.False, "a página também precisa chegar ao parser de mobília");
    }
}
