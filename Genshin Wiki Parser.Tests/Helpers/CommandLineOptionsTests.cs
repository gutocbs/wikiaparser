using Genshin.Wiki.Parser.Helpers;
using Genshin.Wiki.Parser.Settings;

namespace Genshin.Wiki.Parser.Tests.Helpers;

[TestFixture]
public class CommandLineOptionsTests
{
    private static CommandLineOptions Parse(params string[] args) => CommandLineOptions.Parse(args, new RuntimeSettings());

    [Test]
    public void Should_UseSettings_When_ThereAreNoArguments()
    {
        RuntimeSettings settings = new RuntimeSettings
        {
            Defaults = { InputFile = "a.xml", OutputPath = "out" },
            Processing = { ReaderQueueBatches = 3, ReaderBatchSize = 5 },
        };

        Assert.That(CommandLineOptions.Parse([], settings), Is.EqualTo(new CommandLineOptions("a.xml", "out", 3, 5)));
    }

    [Test]
    public void Should_OverrideSettings_When_ArgumentsAreValid()
    {
        CommandLineOptions options = Parse("--input", "b.xml", "--out", "x", "--reader-queue", "0", "--reader-batch", "1");

        Assert.That(options, Is.EqualTo(new CommandLineOptions("b.xml", "x", 0, 1)));
    }

    [TestCase("unknown argument '--inptu'", "--inptu", "b.xml")]
    [TestCase("unknown argument 'b.xml'", "b.xml")]
    [TestCase("'--out' needs a value", "--out")]
    [TestCase("'--input' needs a value", "--input", "--out", "x")]
    [TestCase("'--out' needs a value", "--out", "")]
    [TestCase("'--reader-queue' must be a whole number of 0 or more, but was 'abc'", "--reader-queue", "abc")]
    [TestCase("'--reader-queue' must be a whole number of 0 or more, but was '-5'", "--reader-queue", "-5")]
    [TestCase("'--reader-batch' must be a whole number of 1 or more, but was '0'", "--reader-batch", "0")]
    public void Should_FailWithShortMessage_When_ArgumentIsInvalid(string message, params string[] args)
    {
        Assert.That(() => Parse(args), Throws.TypeOf<InvalidOptionException>().With.Message.Contains(message));
    }
}
