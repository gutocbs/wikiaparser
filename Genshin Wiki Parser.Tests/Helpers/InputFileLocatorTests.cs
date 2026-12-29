using Genshin.Wiki.Parser.Helpers;

namespace Genshin.Wiki.Parser.Tests.Helpers;

/// <summary>Escolha do dump quando o caminho de entrada tem curinga.</summary>
[TestFixture]
public class InputFileLocatorTests
{
    private string _directory = null!;
    private string _pattern = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Directory.CreateTempSubdirectory("wikiaparser-input-").FullName;
        _pattern = Path.Combine(_directory, "gensinimpact_pages*.xml");
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(_directory, recursive: true);
    }

    private string CreateFile(string name)
    {
        string path = Path.Combine(_directory, name);
        File.WriteAllText(path, "");
        return path;
    }

    [TestCase("gensinimpact_pages_current.xml")]
    [TestCase("gensinimpact_pages_full.xml")]
    [TestCase("gensinimpact_pages.xml")]
    public void Should_ReturnFile_When_OnlyOneMatches(string name)
    {
        string expected = CreateFile(name);
        CreateFile(name + ".7z");
        CreateFile("other.xml");

        Assert.That(InputFileLocator.Locate(_pattern), Is.EqualTo(expected));
    }

    [Test]
    public void Should_FailListingFiles_When_SeveralMatch()
    {
        CreateFile("gensinimpact_pages_full.xml");
        CreateFile("gensinimpact_pages_current.xml");

        InputFileException error = Assert.Throws<InputFileException>(() => InputFileLocator.Locate(_pattern))!;

        Assert.That(error.Message, Does.Contain("gensinimpact_pages_current.xml, gensinimpact_pages_full.xml"));
        Assert.That(error.Message, Does.Contain("--input"));
    }

    [Test]
    public void Should_Fail_When_NoFileMatches()
        => Assert.That(() => InputFileLocator.Locate(_pattern), Throws.TypeOf<InputFileException>().With.Message.Contains(_pattern));

    [Test]
    public void Should_Fail_When_DirectoryDoesNotExist()
        => Assert.That(() => InputFileLocator.Locate(Path.Combine(_directory, "missing", "*.xml")), Throws.TypeOf<InputFileException>());

    [Test]
    public void Should_Fail_When_FileWithoutWildcardDoesNotExist()
        => Assert.That(() => InputFileLocator.Locate(Path.Combine(_directory, "missing.xml")), Throws.TypeOf<InputFileException>().With.Message.Contains("missing.xml"));

    [Test]
    public void Should_KeepPath_When_ThereIsNoWildcard()
    {
        CreateFile("gensinimpact_pages_full.xml");
        CreateFile("gensinimpact_pages_current.xml");
        string path = Path.Combine(_directory, "gensinimpact_pages_full.xml");

        Assert.That(InputFileLocator.Locate(path), Is.EqualTo(path));
    }
}
