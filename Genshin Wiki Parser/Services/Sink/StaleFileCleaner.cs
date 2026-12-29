using System.Globalization;
using System.Text.RegularExpressions;

namespace Genshin.Wiki.Parser.Services.Sink;

/// <summary>Nomes das partes antigas que foram apagadas e das que não puderam ser.</summary>
public sealed record StaleFiles(IReadOnlyList<string> Removed, IReadOnlyList<string> Failed);

/// <summary>
/// Apaga as partes que sobraram de uma execução anterior, para não misturar dados antigos e novos.
/// Só considera nomes no formato &lt;key&gt;_NN.&lt;extensão&gt; com número maior que o da última parte gravada.
/// </summary>
public static class StaleFileCleaner
{
    public static StaleFiles Remove(string outputDir, string key, string extension, int filesWritten)
    {
        List<string> removed = [];
        List<string> failed = [];
        // Tipo sem itens costuma ser mudança de formato na wiki: os dados antigos ainda podem ser os únicos
        if (filesWritten == 0) return new StaleFiles(removed, failed);

        Regex partName = new Regex($@"^{Regex.Escape(key)}_(\d{{2,9}})\.{Regex.Escape(extension)}$", RegexOptions.CultureInvariant);
        foreach (string path in Directory.GetFiles(outputDir, $"{key}_*").Order(StringComparer.Ordinal))
        {
            string name = Path.GetFileName(path);
            Match match = partName.Match(name);
            if (!match.Success || int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) <= filesWritten) continue;

            try
            {
                File.Delete(path);
                removed.Add(name);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                failed.Add(name);
            }
        }

        return new StaleFiles(removed, failed);
    }
}
