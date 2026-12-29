using Genshin.Wiki.Parser.Models.Character;
using Genshin.Wiki.Parser.Models.Faction;
using Genshin.Wiki.Parser.Models.Location;
using Genshin.Wiki.Parser.Models.XML;
using Genshin.Wiki.Parser.Parsers.Artifact;
using Genshin.Wiki.Parser.Parsers.Book;
using Genshin.Wiki.Parser.Parsers.Character;
using Genshin.Wiki.Parser.Parsers.Enemy;
using Genshin.Wiki.Parser.Parsers.Faction;
using Genshin.Wiki.Parser.Parsers.Furnishing;
using Genshin.Wiki.Parser.Parsers.Item;
using Genshin.Wiki.Parser.Parsers.Location;
using Genshin.Wiki.Parser.Parsers.Quest;
using Genshin.Wiki.Parser.Parsers.Weapon;
using Genshin.Wiki.Parser.Services;
using Genshin.Wiki.Parser.Tests.Support;

namespace Genshin.Wiki.Parser.Tests.Parsers;

/// <summary>
/// Fixa comportamentos relevantes dos parsers para que otimizações e correções não os alterem sem intenção.
/// </summary>
[TestFixture]
public class ParserBehaviorTests
{
    private PlayableCharacterService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _service = new PlayableCharacterService();
    }

    private static Page CreatePage(string title, string text) => TestPages.Create(title, text);

    private bool Set(Page page) => TestPages.Set(_service, page);

    private const string AmberPage = "{{Character Tabs}}\n{{Character Infobox\n|name = Amber\n|type = Playable\n}}\n'''Amber''' was an Outrider.";
    private const string LorePage = "{{Character Tabs}}\n==Personality==\nCheerful.";
    private const string NamecardPage = "{{Item Infobox\n|id = 1\n|type = Namecard\n|group = Character Namecards\n|description = Card.\n}}\nIt is a [[Namecard]] obtained by friendship.";

    [Test]
    public void Should_AttachLore_When_LorePageComesBeforeCharacter()
    {
        Page lore = CreatePage("Amber/Lore", LorePage);
        Page amber = CreatePage("Amber", AmberPage);

        Set(lore);
        Set(amber);

        var character = (PlayableCharacterDto)amber.About!;
        Assert.That(character.Lore?.Personality, Is.EqualTo("Cheerful."));
        Assert.That(lore.About, Is.Null, "subpáginas não geram entidade própria");
    }

    [Test]
    public void Should_AttachLore_When_LorePageComesAfterCharacter()
    {
        Page amber = CreatePage("Amber", AmberPage);
        Set(amber);

        Set(CreatePage("Amber/Lore", LorePage));

        Assert.That(((PlayableCharacterDto)amber.About!).Lore?.Personality, Is.EqualTo("Cheerful."));
    }

    [Test]
    public void Should_AttachNamecard_When_NamecardComesAfterCharacter()
    {
        Page amber = CreatePage("Amber", AmberPage);
        Set(amber);

        Set(CreatePage("Amber: Outrider", NamecardPage));

        Assert.That(((PlayableCharacterDto)amber.About!).Namecard?.Title, Is.EqualTo("Outrider"));
    }

    [Test]
    public void Should_AttachNamecard_When_NamecardComesBeforeCharacter()
    {
        Set(CreatePage("Amber: Outrider", NamecardPage));
        Page amber = CreatePage("Amber", AmberPage);

        Set(amber);

        Assert.That(((PlayableCharacterDto)amber.About!).Namecard?.Title, Is.EqualTo("Outrider"));
    }

    [Test]
    public void Should_RequireCharacterTabs_When_ParsingPlayableCharacters()
    {
        Page page = CreatePage("Amber", AmberPage.Replace("{{Character Tabs}}", ""));

        bool parsed = Set(page);

        Assert.That(parsed, Is.False);
    }

    [Test]
    public void Should_KeepAllNpcsAndDescriptions_When_LocationListsSeveral()
    {
        const string text = "{{Location Infobox\n|type = Tavern\n}}\n==NPCs==\n* [[Charles]]\n* [[Diluc]]\n==Descriptions==\n{{Description|One.|Map}}\n{{Description|Two.|Other}}";

        LocationDto? location = LocationParser.TryParse(text, "Angel's Share");

        Assert.That(location!.Npcs, Is.EqualTo(new[] { "Charles", "Diluc" }));
        Assert.That(location.Descriptions.Select(d => d.Text), Is.EqualTo(new[] { "One.", "Two." }));
    }

    [Test]
    public void Should_KeepWholeDescription_When_ItHasLinksAndTemplates()
    {
        const string text = "{{Location Infobox\n|type = Tavern\n}}\n==Descriptions==\n{{Description|See [[A|B]] and {{Color|Geo}} now.|[[Map|World Map]]}}\n{{Description|No source.}}\n{{Description|Three.|Map|extra}}";

        LocationDto? location = LocationParser.TryParse(text, "Angel's Share");

        Assert.That(location!.Descriptions.Select(d => (d.Text, d.Source)), Is.EqualTo(new (string, string?)[]
        {
            ("See B and Geo now.", "World Map"), ("No source.", null), ("Three.", "Map"),
        }));
    }

    [Test]
    public void Should_IgnoreCommentedEntries_When_ReadingLocationSections()
    {
        const string text = "{{Location Infobox\n|type = Tavern\n}}\n==NPCs==\n* [[Diluc]]\n<!--\n* [[Old]]\n-->\n==Descriptions==\n<!--\n{{Description|Old.|Map}}\n-->\n{{Description/Viewpoint|View}}\n{{Description|New.|Map}}";

        LocationDto? location = LocationParser.TryParse(text, "Angel's Share");

        Assert.That(location!.Npcs, Is.EqualTo(new[] { "Diluc" }));
        Assert.That(location.Descriptions.Select(d => d.Text), Is.EqualTo(new[] { "New." }));
    }

    [Test]
    public void Should_SkipEmptyBullets_When_ReadingFactionPeople()
    {
        const string text = "{{Faction Infobox\n|region = R\n}}\n===Employees===\n* \n* Verr Goldet — Boss\n\n==Members==\n====Former Members====\n*\n* Yun Hui (unknown)";

        FactionDto? faction = FactionParser.TryParse(text, "F");

        Assert.That(faction!.EmployeesByGroup!["Employees"].Select(e => (e.Name, e.Role)), Is.EqualTo(new[] { ("Verr Goldet", "Boss") }));
        Assert.That(faction.FormerMembers!.Select(e => e.Name), Is.EqualTo(new[] { "Yun Hui" }));
    }

    [TestCase("Character_Infobox")]
    [TestCase("Weapon_Infobox")]
    [TestCase("Artifact_Infobox")]
    [TestCase("Enemy_Infobox")]
    [TestCase("Faction_Infobox")]
    [TestCase("Book_Collection_Infobox")]
    [TestCase("Location_Infobox")]
    [TestCase("Item_Infobox")]
    [TestCase("Furnishing_Infobox")]
    [TestCase("Quest_Infobox")]
    public void Should_ParsePage_When_InfoboxNameUsesUnderscore(string infobox)
    {
        string text = "{{" + infobox + "\n|title = X\n|type = NPC\n|set = S\n|piece = P\n|region = R\n|category = C\n|id = 1\n}}";

        object? parsed = infobox switch
        {
            "Character_Infobox" => NpcParser.TryParse(text, "X"),
            "Weapon_Infobox" => WeaponParser.TryParse(text),
            "Artifact_Infobox" => ArtifactParser.TryParse(text),
            "Enemy_Infobox" => EnemyParser.TryParse(text, "X"),
            "Faction_Infobox" => FactionParser.TryParse(text, "X"),
            "Book_Collection_Infobox" => BookCollectionParser.TryParse(text, "X"),
            "Location_Infobox" => LocationParser.TryParse(text, "X"),
            "Item_Infobox" => ItemParser.TryParse(text, "X"),
            "Furnishing_Infobox" => FurnishingParser.TryParse(text, "X"),
            _ => QuestParser.TryParse(text, "X"),
        };

        Assert.That(parsed, Is.Not.Null);
    }
}
