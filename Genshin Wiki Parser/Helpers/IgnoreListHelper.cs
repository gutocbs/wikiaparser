using Newtonsoft.Json;

namespace Genshin.Wiki.Parser.Helpers;

public static class IgnoreListHelper
{
    public sealed class IgnoreConfig
    {
        [JsonProperty("titles")]
        public List<string> Titles { get; set; } = new();

        [JsonProperty("keywords")]
        public List<string> Keywords { get; set; } = new();
    }

    public static (HashSet<string> Titles, List<string> Keywords) Load(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Arquivo de ignore não encontrado: {path}");

        string json = File.ReadAllText(path);
        IgnoreConfig config = JsonConvert.DeserializeObject<IgnoreConfig>(json)
                              ?? new IgnoreConfig();

        HashSet<string> titleSet = new HashSet<string>(config.Titles, StringComparer.OrdinalIgnoreCase);
        List<string> keywordList = config.Keywords;

        return (titleSet, keywordList);
    }

    public static bool ShouldIgnore(string title, HashSet<string> ignoreTitles, List<string> ignoreKeywords)
    {
        if (string.IsNullOrEmpty(title))
            return false;

        if (ignoreTitles.Any(k => MatchesTitle(title, k)))
            return true;

        // Contém palavra-chave
        if (ignoreKeywords.Any(k => title.Contains(k, StringComparison.OrdinalIgnoreCase)))
            return true;

        return false;
    }
    
    // "File:" e outros namespaces só valem no início do título; "Case File: ..." é uma página comum
    private static bool MatchesTitle(string title, string ignored)
        => ignored.EndsWith(':')
            ? title.StartsWith(ignored, StringComparison.OrdinalIgnoreCase)
            : title.Contains(ignored, StringComparison.OrdinalIgnoreCase);

    public static bool ShouldIgnore(string title, List<string> ignoreKeywords)
    {
        if (string.IsNullOrEmpty(title))
            return false;

        // Contém palavra-chave
        if (ignoreKeywords.Any(k => title.Contains(k, StringComparison.OrdinalIgnoreCase)))
            return true;

        return false;
    }
}