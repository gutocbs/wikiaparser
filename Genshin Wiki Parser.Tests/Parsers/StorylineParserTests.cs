using Genshin.Wiki.Parser.Parsers.Character;

namespace Genshin.Wiki.Parser.Tests.Parsers;

[TestFixture]
public class StorylineParserTests
{
    private const string Storyline = "{{Character Tabs}}\n==Profile==\n===Personality===\nCalm.\n===Appearance===\nTall.\n==History==\n===Background===\nOld [[god]].\n===Present Day===\nRetired.\n==Trivia==\nT";

    [Test]
    public void Should_KeepSubsectionTitles_When_ReadingHistory()
    {
        StorylineContent content = StorylineParser.TryParse(Storyline, "Zhongli/Storyline")!;

        Assert.That(content.History, Is.EqualTo("Background\nOld god.\nPresent Day\nRetired."));
        Assert.That(content.Personality, Is.EqualTo("Calm."));
        Assert.That(content.Appearance, Is.EqualTo("Tall."));
    }

    [Test]
    public void Should_UseStorySection_When_HistoryIsMissing()
        => Assert.That(StorylineParser.TryParse("==Story==\nOnce.\n==Trivia==\nT", "Zhongli/Storyline")!.History, Is.EqualTo("Once."));

    [Test]
    public void Should_ReturnNull_When_PageIsNotStoryline()
        => Assert.That(StorylineParser.TryParse(Storyline, "Zhongli"), Is.Null);

    [Test]
    public void Should_ReturnNull_When_NoSectionIsFound()
        => Assert.That(StorylineParser.TryParse("{{Character Tabs}}\n==Trivia==\nT", "Zhongli/Storyline"), Is.Null);
}
