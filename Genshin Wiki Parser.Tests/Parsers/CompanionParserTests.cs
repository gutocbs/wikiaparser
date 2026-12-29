using Genshin.Wiki.Parser.Models.Character;
using Genshin.Wiki.Parser.Parsers.Character;

namespace Genshin.Wiki.Parser.Tests.Parsers;

[TestFixture]
public class CompanionParserTests
{
    private const string Dialogue = "==Dialogue==\n{{Dialogue Start}}\n;(Unlocks at Friendship Level 4)\n:{{A|hi.ogg}} '''Amber:''' Hello.\n:{{DIcon}} How are you?\n:{{DIcon}} Busy?\n::'''Amber:''' Fine.\n::{{DIcon}} Really?\n:::'''Amber:''' Yes.\n{{Dialogue End}}";

    [Test]
    public void Should_ReadQuotesAndDialogue_When_CompanionPageHasDialogueSections()
    {
        const string text = "==Idle Quotes==\n{{Dialogue Start}}\n:{{DIcon|Idle}} Hey!\n{{Dialogue End}}\n==Dialogue==\n{{Dialogue Start}}\n:'''Amber:''' Hi\n{{Dialogue End}}";

        CompanionDto? companion = CompanionParser.TryParse(text, "Amber/Companion");

        Assert.That(companion?.IdleQuotes?.Select(q => q.Text), Is.EqualTo(new[] { "Hey!" }));
        Assert.That(companion?.Dialogues?.Single().Entries?.Select(e => e.Text), Is.EqualTo(new[] { "Hi" }));
    }

    [Test]
    public void Should_NumberChoiceGroups_When_ReadingDialogue()
    {
        CompanionDialogueScenarioDto scenario = CompanionParser.TryParse(Dialogue, "Amber/Companion")!.Dialogues!.Single();

        Assert.That(scenario.Conditions, Is.EqualTo(new[] { "Unlocks at Friendship Level 4" }));
        Assert.That(scenario.Entries!.Select(e => (e.Role, e.Text, e.ChoiceGroup)), Is.EqualTo(new (string, string?, string?)[]
        {
            ("NPC", "Hello.", null), ("Player", "How are you?", "1"), ("Player", "Busy?", "1"),
            ("NPC", "Fine.", "1"), ("Player", "Really?", "2"), ("NPC", "Yes.", "2"),
        }));
        Assert.That(scenario.Entries![0].AudioFiles, Is.EqualTo(new[] { "hi.ogg" }));
    }

    [TestCase(";(Unlocks at Friendship Level 4)")]
    [TestCase("----")]
    public void Should_EndChoiceGroup_When_AnotherConversationStarts(string separator)
    {
        string text = "==Dialogue==\n{{Dialogue Start}}\n:{{DIcon}} Bye.\n" + separator + "\n:'''Amber:''' Hey.\n:{{DIcon}} Chat?\n{{Dialogue End}}";

        CompanionDialogueScenarioDto scenario = CompanionParser.TryParse(text, "Amber/Companion")!.Dialogues!.Single();

        Assert.That(scenario.Entries!.Select(e => e.ChoiceGroup), Is.EqualTo(new[] { "1", null, "2" }));
    }

    [Test]
    public void Should_ReadEveryScenario_When_SpecialDialogueHasSubsections()
    {
        const string block = "{{Dialogue Start}}\n:{{DIcon}} Hello?\n::'''Amber:''' Hi.\n{{Dialogue End}}\n";

        List<CompanionDialogueScenarioDto> scenarios = CompanionParser
            .TryParse("==Special Dialogue==\n===Morning===\n" + block + "===Evening===\n" + block + "==Trivia==\nT", "Amber/Companion")!
            .Dialogues!;

        Assert.That(scenarios.Select(s => s.ScenarioTitle), Is.EqualTo(new[] { "Morning", "Evening" }));
        Assert.That(scenarios.Select(s => s.Entries![0].ChoiceGroup), Is.EqualTo(new[] { "1", "1" }));
    }

    [Test]
    public void Should_ReadBothBlocks_When_SectionHasTwoDialogueBlocks()
    {
        const string text = "==Dialogue==\n{{Dialogue Start}}\n:'''Amber:''' One.\n{{Dialogue End}}\nNote.\n{{Dialogue Start}}\n:'''Amber:''' Two.\n{{Dialogue End}}";

        CompanionDialogueScenarioDto scenario = CompanionParser.TryParse(text, "Amber/Companion")!.Dialogues!.Single();

        Assert.That(scenario.Entries!.Select(e => e.Text), Is.EqualTo(new[] { "One.", "Two." }));
    }

    [Test]
    public void Should_NotShareContextOrGroup_When_BlocksAreSeparate()
    {
        const string text = "==Idle Quotes==\n{{Dialogue Start}}\n;(Nearby)\n:{{DIcon|Idle}} Hey!\n{{Dialogue End}}\n{{Dialogue Start}}\n:{{DIcon|Idle}} Hm.\n{{Dialogue End}}\n"
                            + "==Dialogue==\n{{Dialogue Start}}\n:{{DIcon}} Bye.\n{{Dialogue End}}\n{{Dialogue Start}}\n:'''Amber:''' Hi.\n:{{DIcon}} Chat?\n{{Dialogue End}}";

        CompanionDto companion = CompanionParser.TryParse(text, "Amber/Companion")!;

        Assert.That(companion.IdleQuotes!.Select(q => q.Context), Is.EqualTo(new[] { "Nearby", null }));
        Assert.That(companion.Dialogues!.Single().Entries!.Select(e => e.ChoiceGroup), Is.EqualTo(new[] { "1", null, "2" }));
    }
}
