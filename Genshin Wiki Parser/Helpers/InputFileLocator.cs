namespace Genshin.Wiki.Parser.Helpers;

/// <summary>O dump de entrada não pôde ser escolhido; a mensagem é mostrada no console.</summary>
public sealed class InputFileException(string message) : Exception(message);

/// <summary>Encontra o dump quando o nome tem curinga, porque a wiki muda o final do nome do arquivo.</summary>
public static class InputFileLocator
{
    public static string Locate(string path)
    {
        string pattern = Path.GetFileName(path);
        if (!pattern.Contains('*'))
            return File.Exists(path) ? path : throw new InputFileException($"input file not found: '{path}'.");

        string? directory = Path.GetDirectoryName(path);
        string[] files = Directory.Exists(directory) ? Directory.GetFiles(directory, pattern) : [];

        if (files.Length == 1) return files[0];
        if (files.Length == 0)
            throw new InputFileException($"no input file found matching '{path}'.");

        string names = string.Join(", ", files.Select(Path.GetFileName).Order(StringComparer.OrdinalIgnoreCase));
        throw new InputFileException(
            $"more than one input file matches '{path}': {names}. Keep only one or choose it with --input.");
    }
}
