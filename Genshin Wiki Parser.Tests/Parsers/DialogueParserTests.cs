using Genshin.Wiki.Parser.Models.Quest;
using Genshin.Wiki.Parser.Parsers.Character;
using Genshin.Wiki.Parser.Parsers.Quest;

namespace Genshin.Wiki.Parser.Tests.Parsers;

/// <summary>Quests e NPCs leem blocos de diálogo com a mesma marcação e devem limpar os mesmos resíduos.</summary>
[TestFixture]
public class DialogueParserTests
{
    private static List<DialogueLine> ReadLines(string kind, params string[] lines)
    {
        string block = "{{Dialogue Start}}\n" + string.Join('\n', lines) + "\n{{Dialogue End}}";
        List<DialogueSection> sections = kind == "quest"
            ? QuestParser.TryParse("{{Quest Infobox\n|type = World\n}}\n" + block, "Q")!.Dialogues
            : NpcParser.TryParse("{{Character Infobox\n|type = NPC\n}}\n" + block, "N")!.Dialogues;
        return sections.SelectMany(s => s.Lines).ToList();
    }

    [TestCase("quest", ":{{DIcon}} Not yet.")]
    [TestCase("quest", "::{{DIcon}} Not yet.")]
    [TestCase("quest", ":::{{DIcon|Quest}} Not yet.")]
    [TestCase("quest", ": {{DIcon}}Not yet.")]
    [TestCase("quest", ":{{DIcon<!--|Exit-->}} Not yet.")]
    [TestCase("npc", "::{{DIcon}}Not yet.")]
    [TestCase("npc", ":{{DIcon|Shop}} Not yet.")]
    public void Should_MarkChoiceWithCleanText_When_LineHasDialogueIcon(string kind, string line)
    {
        DialogueLine choice = ReadLines(kind, line).Single();

        Assert.That((choice.Speaker, choice.Text), Is.EqualTo(("[Choice]", "Not yet.")));
    }

    [TestCase("quest")]
    [TestCase("npc")]
    public void Should_SkipChoice_When_IconHasNoText(string kind)
    {
        Assert.That(ReadLines(kind, ":{{DIcon}}", ":'''Paimon:''' Hi."), Has.Count.EqualTo(1));
    }

    [TestCase("quest")]
    [TestCase("npc")]
    public void Should_RemoveLeadingColons_When_LineHasNoSpeaker(string kind)
    {
        DialogueLine line = ReadLines(kind, "::(You look around: nothing.)").Single();

        Assert.That((line.Speaker, line.Text), Is.EqualTo(((string?)null, "(You look around: nothing.)")));
    }

    [TestCase("quest")]
    [TestCase("npc")]
    public void Should_KeepSpeaker_When_LineIsNested(string kind)
    {
        DialogueLine line = ReadLines(kind, "::{{A|vo.ogg}} '''Paimon:''' Look: a chest!").Single();

        Assert.That((line.Speaker, line.Text), Is.EqualTo(("Paimon", "Look: a chest!")));
    }

    [Test]
    public void Should_KeepSpeaker_When_IconComesBeforeSpeaker()
    {
        DialogueLine line = ReadLines("quest", "::{{DIcon|Talk}} '''Toy Man:''' Agh!").Single();

        Assert.That((line.Speaker, line.Text), Is.EqualTo(("Toy Man", "Agh!")));
    }
}
