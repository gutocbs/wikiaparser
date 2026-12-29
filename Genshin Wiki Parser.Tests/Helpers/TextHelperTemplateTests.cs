using Genshin.Wiki.Parser.Helpers;

namespace Genshin.Wiki.Parser.Tests.Helpers;

/// <summary>Leitura de templates e de seus campos nos formatos encontrados em dumps reais.</summary>
[TestFixture]
public class TextHelperTemplateTests
{
    [Test]
    public void Should_KeepNestedTemplates_When_ExtractingTemplate()
        => Assert.That(TextHelper.ExtractTemplate("Item Infobox", "{{Item Infobox|a = {{X}}|b = 2}} tail"),
            Is.EqualTo("|a = {{X}}|b = 2"));

    [Test]
    public void Should_ReturnEachBlock_When_ExtractingSeveralTemplates()
        => Assert.That(TextHelper.ExtractTemplates("Q", "{{Q|1 {{X|y}}}} mid {{Q|2}}"), Is.EqualTo(new[] { "|1 {{X|y}}", "|2" }));

    [TestCase("{{Item Infobox\n|a = 1", "\n|a = 1")]
    [TestCase("{{Item Infobox\n|a = {{X}}", "\n|a = {{X}}")]
    public void Should_ReadToEnd_When_TemplateIsNotClosed(string text, string expected)
    {
        Assert.That(TextHelper.ExtractTemplate("Item Infobox", text), Is.EqualTo(expected));
        Assert.That(TextHelper.ExtractTemplates("Item Infobox", text), Is.EqualTo(new[] { expected }));
    }

    [Test]
    public void Should_NotAbsorbNextField_When_ParamIsEmpty()
    {
        Dictionary<string, string> map = TextHelper.ParseTemplateParams("\n|area = \n|chapter = X\n|last =");

        Assert.That(map["area"], Is.Empty);
        Assert.That(map["chapter"], Is.EqualTo("X"));
        Assert.That(map["last"], Is.Empty);
    }

    [Test]
    public void Should_KeepMultilineValue_When_ParamSpansLines()
        => Assert.That(TextHelper.ParseTemplateParams("\n|a = one\ntwo\n|b = 3")["a"], Is.EqualTo("one\ntwo"));

    [TestCase("Character Infobox\n|image = A.png\n|name = Zhongli\n|type = Quest NPC")]
    [TestCase("Character Infobox\n|image = <gallery>A.png|Card</gallery>\n|name = Zhongli")]
    [TestCase("Character Infobox\n|image = A.png\n<!--Info-->|name = Zhongli")]
    public void Should_KeepNextField_When_ImageHasNoMultilineGallery(string infobox)
        => Assert.That(TextHelper.ParseTemplateFields(infobox).GetValueOrDefault("name"), Is.EqualTo("Zhongli"));

    [TestCase("Character Infobox\n<!--Info-->|type = Playable\n|quality = 4")]
    [TestCase("Character Infobox\n|image = <gallery>\nA.png|Card\n</gallery>\n\n<!-- a --> <!-- b -->|type = Playable")]
    public void Should_ReadField_When_CommentComesFirstOnTheLine(string infobox)
    {
        Assert.That(TextHelper.ParseTemplateFields(infobox).GetValueOrDefault("type"), Is.EqualTo("Playable"));
        Assert.That(TextHelper.ParseTemplateFields(infobox, "Character Infobox").GetValueOrDefault("type"), Is.EqualTo("Playable"));
    }

    [Test]
    public void Should_IgnoreField_When_ItIsCommentedOut()
    {
        const string infobox = "Character Infobox\n|name = A\n<!--|type = Old-->\n|quality = 4";

        Assert.That(TextHelper.ParseTemplateFields(infobox).Keys, Is.EquivalentTo(new[] { "name", "quality" }));
        Assert.That(TextHelper.ParseTemplateFields(infobox, "Character Infobox").Keys, Is.EquivalentTo(new[] { "name", "quality" }));
    }

    [TestCase("{{Item Infobox\n|id = 1\n}}")]
    [TestCase("{{Item_Infobox\n|id = 1\n}}")]
    [TestCase("{{item_infobox\n|id = 1\n}}")]
    public void Should_ReadInfobox_When_NameUsesSpaceOrUnderscore(string text)
    {
        Assert.That(TextHelper.ContainsTemplate(text, "Item Infobox"), Is.True);
        Assert.That(TextHelper.ExtractTemplate("Item Infobox", text)!.Trim(), Is.EqualTo("|id = 1"));
        string block = TextHelper.ExtractTemplateBlock(text, "Item Infobox")!;
        Assert.That(TextHelper.ParseTemplateFields(block, "Item Infobox")["id"], Is.EqualTo("1"));
    }

    [Test]
    public void Should_NotMatchLongerName_When_CheckingTemplate()
    {
        const string text = "{{Artifact Set Infobox|a=1}}";

        Assert.That(TextHelper.ContainsTemplate(text, "Artifact Infobox"), Is.False);
        Assert.That(TextHelper.ExtractTemplateBlock(text, "Artifact Infobox"), Is.Null);
    }
}
