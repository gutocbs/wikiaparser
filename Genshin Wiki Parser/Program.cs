using Genshin.Wiki.Parser.Helpers;
using Genshin.Wiki.Parser.Models.Parse;
using Genshin.Wiki.Parser.Settings;

namespace Genshin.Wiki.Parser;

class Program
{
    static void Main(string[] args)
    {
        RunMetrics.Start();
        RuntimeSettings runtimeSettings = JsonConfigReader.Load<RuntimeSettings>("runtime-settings.json");
        ParserRegistrationSettings parserRegistrationSettings = JsonConfigReader.Load<ParserRegistrationSettings>("parser-registrations.json");
        ExportSettings exportSettings = JsonConfigReader.Load<ExportSettings>("export-settings.json");

        CommandLineOptions options;
        string path;
        try
        {
            options = CommandLineOptions.Parse(args, runtimeSettings);
            path = InputFileLocator.Locate(ResolveFromBaseDirectory(options.InputFile));
        }
        catch (Exception error) when (error is InvalidOptionException or InputFileException)
        {
            Console.Error.WriteLine("ERROR: " + error.Message);
            Environment.ExitCode = 1;
            return;
        }

        Console.WriteLine("Reading file " + path);

        ExportReport report = MediaWikiFilter.Process(
            path,
            ignoreListPath: ResolveFromBaseDirectory(runtimeSettings.Defaults.IgnoreListPath),
            outputPath: options.OutputPath,
            parsers: parserRegistrationSettings.ToParserRegistrations(),
            exportSettings: exportSettings,
            readerQueueBatches: options.ReaderQueueBatches,
            readerBatchSize: options.ReaderBatchSize
        );

        Console.WriteLine("File parsed successfully!");
        ExportSummary.Print(report, Console.Out, Console.Error);
        RunMetrics.Print();
    }

    private static string ResolveFromBaseDirectory(string path)
    {
        if (Path.IsPathRooted(path)) return path;
        return Path.Combine(AppContext.BaseDirectory, path);
    }
}
