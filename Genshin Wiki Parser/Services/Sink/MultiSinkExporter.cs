using Genshin.Wiki.Parser.Models.Parse;
using Genshin.Wiki.Parser.Models.XML;
using Genshin.Wiki.Parser.Settings;

namespace Genshin.Wiki.Parser.Services.Sink;

public static class MultiSinkExporter
{
    /// <summary>Grava os arquivos de cada tipo e devolve a quantidade de itens, na ordem dos registros.</summary>
    public static IReadOnlyList<TypeCount> ExportPerType(
        IEnumerable<Page?> pages,
        IEnumerable<ParserRegistration> parsers,
        string outputDir,
        ExportSettings exportSettings,
        Func<Page, bool>? pagePredicate = null, // filtro extra (ex.: ignore list),
        string fileExtension = "txt"
    )
    {
        ParserRegistration[] parserRegistrations = parsers as ParserRegistration[] ?? parsers.ToArray();
        Dictionary<string, int> counts = parserRegistrations.ToDictionary(p => p.Key, _ => 0);
        Dictionary<string, SharedArraySink<object>> sinks = new Dictionary<string, SharedArraySink<object>>();

        foreach (ParserRegistration parser in parserRegistrations)
        {
            sinks[parser.Key] = new SharedArraySink<object>(
                outRoot: Path.Combine(outputDir),
                fileExtension: fileExtension,
                filePrefix: parser.Key,
                maxBytesPerFile: exportSettings.ShardedArraySink.MaxBytesPerFile,
                maxWordsPerFile: exportSettings.ShardedArraySink.MaxWordsPerFile,
                maxFiles: exportSettings.ShardedArraySink.MaxFiles,
                oversizeBehavior: exportSettings.ShardedArraySink.OversizeItemBehavior,
                jsonOptions: exportSettings.ShardedArraySink.CreateJsonSerializerOptions()
            );
        }

        try
        {

            foreach (Page? page in pages)
            {
                if (page == null) continue;
                if (pagePredicate != null && !pagePredicate(page)) continue;

                foreach (ParserRegistration p in parserRegistrations)
                {
                    if (page.About == null) continue;

                    if (page.About.ObjectType == p.ObjectType && !string.IsNullOrWhiteSpace(page.title))
                    {
                        sinks[p.Key].Write(page.About);
                        counts[p.Key]++;
                    }
                }
            }
        }
        finally
        {
            // fecha todos os arquivos mesmo se der erro
            foreach (SharedArraySink<object> s in sinks.Values) s.Dispose();
        }

        return parserRegistrations.Select(p => new TypeCount(p.Key, counts[p.Key], sinks[p.Key].FileCount)).ToArray();
    }
}
