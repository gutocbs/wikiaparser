using System.Text.Json;
using Genshin.Wiki.Parser.Helpers;
using Genshin.Wiki.Parser.Models.Parse;
using Genshin.Wiki.Parser.Services;
using Genshin.Wiki.Parser.Settings;
using Genshin.Wiki.Parser.Tests.Support;

namespace Genshin.Wiki.Parser.Tests.Pipeline;

/// <summary>
/// Executa o pipeline completo sobre o mini-dump sintético e compara cada arquivo gerado com o snapshot.
/// É a rede de segurança principal das otimizações: a saída tem de continuar byte a byte igual.
/// </summary>
[TestFixture]
public class PipelineCharacterizationTests
{
    private string _outDir = null!;

    [SetUp]
    public void SetUp()
    {
        _outDir = Path.Combine(Path.GetTempPath(), "wikiaparser-pipeline-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_outDir)) Directory.Delete(_outDir, recursive: true);
    }

    // Único ponto que conhece a assinatura de entrada do pipeline. Usa os mesmos arquivos de configuração do programa.
    private static ExportReport RunPipeline(string dumpPath, string outputPath, int readerQueueBatches = 0, int readerBatchSize = 64)
    {
        ParserRegistrationSettings registrations = JsonConfigReader.Load<ParserRegistrationSettings>(ConfigPath("parser-registrations.json"));
        ExportSettings exportSettings = JsonConfigReader.Load<ExportSettings>(ConfigPath("export-settings.json"));

        return MediaWikiFilter.Process(dumpPath, AppPath("IgnoreList.json"), outputPath,
            registrations.ToParserRegistrations(), exportSettings, readerQueueBatches, readerBatchSize);
    }

    private static string AppPath(string relativePath)
        => Path.GetFullPath(Path.Combine(TestPaths.ProjectDirectory, "..", "Genshin Wiki Parser", relativePath));

    private static string ConfigPath(string fileName) => AppPath(Path.Combine("Configuration", fileName));

    [Test]
    public void Should_ProduceSnapshotFiles_When_ProcessingMiniDump()
    {
        RunPipeline(TestPaths.Fixture("mini-dump.xml"), _outDir);

        string[] files = Directory.GetFiles(_outDir).Select(Path.GetFileName).OrderBy(f => f, StringComparer.Ordinal).ToArray()!;
        Snapshot.MatchText(string.Join("\n", files), "Pipeline/_files.txt");
        foreach (string file in files)
            Snapshot.MatchText(File.ReadAllText(Path.Combine(_outDir, file)), $"Pipeline/{file}");
    }

    // Com a thread de leitura ligada a saída tem de ser idêntica à do modo sequencial (mesmos snapshots).
    [TestCase(8, 64)]
    [TestCase(1, 1)]
    [TestCase(2, 3)]
    [TestCase(1, 1000)]
    public void Should_MatchSequentialSnapshots_When_UsingReaderThread(int readerQueueBatches, int readerBatchSize)
    {
        RunPipeline(TestPaths.Fixture("mini-dump.xml"), _outDir, readerQueueBatches, readerBatchSize);

        string[] files = Directory.GetFiles(_outDir).Select(Path.GetFileName).OrderBy(f => f, StringComparer.Ordinal).ToArray()!;
        Snapshot.MatchText(string.Join('\n', files), "Pipeline/_files.txt");
        foreach (string file in files)
            Snapshot.MatchText(File.ReadAllText(Path.Combine(_outDir, file)), $"Pipeline/{file}");
    }

    [TestCase(0)]
    [TestCase(8)]
    public void Should_ReportCounts_When_ProcessingMiniDump(int readerQueueBatches)
    {
        ExportReport report = RunPipeline(TestPaths.Fixture("mini-dump.xml"), _outDir, readerQueueBatches);

        foreach (TypeCount type in report.Types)
        {
            int written = Directory.GetFiles(_outDir, type.Key + "_*.txt")
                .Sum(file => JsonDocument.Parse(File.ReadAllText(file)).RootElement.GetArrayLength());
            Assert.That(type.Count, Is.EqualTo(written), type.Key);
        }

        (HashSet<string> titles, List<string> keywords) = IgnoreListHelper.Load(AppPath("IgnoreList.json"));
        int pagesRead = MediaWikiPageReader
            .ReadPages(TestPaths.Fixture("mini-dump.xml"), title => IgnoreListHelper.ShouldIgnore(title, titles, keywords)).Count();
        Assert.That(report.PagesRead, Is.EqualTo(pagesRead));
        Assert.That(report.PagesExported, Is.EqualTo(report.Types.Sum(t => t.Count)));
        Assert.That(report.Types.Select(t => t.Key).Take(3), Is.EqualTo(new[] { "playableCharacters", "npcs", "quest" }), "ordem da configuração");
        Assert.That(report.Characters, Is.EqualTo(4));
        Assert.That(report.Parts, Is.EqualTo(new[]
        {
            new CharacterPartCount("Lore", 4, 1),
            new CharacterPartCount("History", 1, 0),
            new CharacterPartCount("VoiceOvers", 2, 0),
            new CharacterPartCount("Companion", 1, 0),
            new CharacterPartCount("Namecard", 2, 1),
        }));
    }

    [Test]
    public void Should_RemoveOldParts_When_OutputFolderHasPreviousRun()
    {
        Directory.CreateDirectory(_outDir);
        File.WriteAllText(Path.Combine(_outDir, "npcs_02.txt"), "[]");
        File.WriteAllText(Path.Combine(_outDir, "notes.txt"), "mine");

        ExportReport report = RunPipeline(TestPaths.Fixture("mini-dump.xml"), _outDir);

        Assert.That(report.OldFilesRemoved, Is.EqualTo(new[] { "npcs_02.txt" }));
        Assert.That(File.Exists(Path.Combine(_outDir, "npcs_02.txt")), Is.False);
        Assert.That(File.Exists(Path.Combine(_outDir, "notes.txt")), Is.True);
    }

    [Test]
    public void Should_ProduceIdenticalOutput_When_RunTwice()
    {
        string secondOut = _outDir + "-2";
        try
        {
            RunPipeline(TestPaths.Fixture("mini-dump.xml"), _outDir);
            RunPipeline(TestPaths.Fixture("mini-dump.xml"), secondOut);

            foreach (string file in Directory.GetFiles(_outDir))
                Assert.That(File.ReadAllBytes(Path.Combine(secondOut, Path.GetFileName(file))),
                    Is.EqualTo(File.ReadAllBytes(file)), Path.GetFileName(file));
        }
        finally
        {
            if (Directory.Exists(secondOut)) Directory.Delete(secondOut, recursive: true);
        }
    }
}
