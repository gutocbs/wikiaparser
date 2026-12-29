using System.Globalization;
using Genshin.Wiki.Parser.Settings;

namespace Genshin.Wiki.Parser.Helpers;

/// <summary>Argumento de linha de comando inválido; a mensagem é mostrada no console.</summary>
public sealed class InvalidOptionException(string message) : Exception(message);

/// <summary>Opções da execução: os argumentos informados e, para os demais, runtime-settings.json.</summary>
public sealed record CommandLineOptions(string InputFile, string OutputPath, int ReaderQueueBatches, int ReaderBatchSize)
{
    public static CommandLineOptions Parse(string[] args, RuntimeSettings settings)
    {
        CommandLineOptions options = new CommandLineOptions(
            settings.Defaults.InputFile,
            settings.Defaults.OutputPath,
            settings.Processing.ReaderQueueBatches,
            settings.Processing.ReaderBatchSize);

        for (int i = 0; i < args.Length; i += 2)
        {
            string name = args[i];
            options = name switch
            {
                "--input" => options with { InputFile = ReadValue(args, i) },
                "--out" => options with { OutputPath = ReadValue(args, i) },
                "--reader-queue" => options with { ReaderQueueBatches = ReadNumber(args, i, minimum: 0) },
                "--reader-batch" => options with { ReaderBatchSize = ReadNumber(args, i, minimum: 1) },
                _ => throw new InvalidOptionException(
                    $"unknown argument '{name}'. Use --input, --out, --reader-queue or --reader-batch."),
            };
        }

        return options;
    }

    private static string ReadValue(string[] args, int index)
    {
        string? value = args.ElementAtOrDefault(index + 1);
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith("--", StringComparison.Ordinal))
            throw new InvalidOptionException($"'{args[index]}' needs a value.");
        return value;
    }

    private static int ReadNumber(string[] args, int index, int minimum)
    {
        string value = ReadValue(args, index);
        if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number) || number < minimum)
            throw new InvalidOptionException($"'{args[index]}' must be a whole number of {minimum} or more, but was '{value}'.");
        return number;
    }
}
