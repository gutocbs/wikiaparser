using Genshin.Wiki.Parser.Models.Parse;

namespace Genshin.Wiki.Parser.Helpers;

/// <summary>
/// Imprime o resumo da exportação e avisa quando um tipo ou uma parte de personagem sai vazio,
/// o que costuma indicar mudança de formato na wiki.
/// </summary>
public static class ExportSummary
{
    public static void Print(ExportReport report, TextWriter output, TextWriter error)
    {
        output.WriteLine("---- Export summary ----");
        output.WriteLine($"pages: read = {report.PagesRead}, exported = {report.PagesExported}");
        foreach (TypeCount type in report.Types)
            output.WriteLine($"{type.Key} = {type.Count}");
        output.WriteLine("character parts: " + string.Join(", ", report.Parts.Select(p => $"{p.Name} = {p.Attached}")));
        output.WriteLine("parts without character: " + string.Join(", ", report.Parts.Select(p => $"{p.Name} = {p.WithoutCharacter}")));
        if (report.OldFilesRemoved.Count > 0)
            output.WriteLine("old files removed: " + string.Join(", ", report.OldFilesRemoved));
        if (report.OldFilesNotRemoved.Count > 0)
            error.WriteLine($"WARNING: old files could not be removed: {string.Join(", ", report.OldFilesNotRemoved)}. They belong to a previous run.");

        foreach (TypeCount type in report.Types.Where(t => t.Count == 0))
            error.WriteLine($"WARNING: no items exported for '{type.Key}'. The wiki format may have changed.");

        if (report.Characters == 0) return;
        foreach (CharacterPartCount part in report.Parts.Where(p => p.Attached == 0))
            error.WriteLine($"WARNING: no character has '{part.Name}'. The wiki format may have changed.");
    }
}
