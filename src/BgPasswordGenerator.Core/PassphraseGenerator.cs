using System.Globalization;
using System.Security.Cryptography;

namespace BgPasswordGenerator.Core;

public static class PassphraseGenerator
{
    public const int MinWords = 3;
    public const int MaxWords = 12;
    public const int DefaultWords = 6;
    public const string DefaultSeparator = "-";

    /// <summary>The separators the apps offer, with their labels.</summary>
    public static readonly IReadOnlyList<(string Value, string Label)> Separators =
    [
        ("-", "Hyphen (-)"),
        (" ", "Space"),
        (".", "Period (.)"),
        ("_", "Underscore (_)"),
    ];

    private static readonly Lazy<string[]> WordList = new(LoadWordList);

    public static int WordListSize => WordList.Value.Length;

    /// <summary>
    /// Picks words uniformly from the EFF Large Wordlist with a CSPRNG. With <paramref name="includeNumber"/>,
    /// one random word gets a random digit appended.
    /// </summary>
    public static string Generate(int wordCount, string separator, bool capitalize, bool includeNumber)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(wordCount, 1);

        var list = WordList.Value;
        var words = new string[wordCount];
        for (var i = 0; i < wordCount; i++)
        {
            var word = list[RandomNumberGenerator.GetInt32(list.Length)];
            words[i] = capitalize ? char.ToUpperInvariant(word[0]) + word[1..] : word;
        }
        if (includeNumber)
        {
            words[RandomNumberGenerator.GetInt32(wordCount)] += RandomNumberGenerator.GetInt32(10).ToString(CultureInfo.InvariantCulture);
        }
        return string.Join(separator, words);
    }

    /// <summary>
    /// Entropy in bits. Capitals and the separator are fixed choices and add nothing; the digit adds
    /// one of ten values placed after one of the words.
    /// </summary>
    public static double EntropyBits(int wordCount, bool includeNumber) =>
        wordCount * Math.Log2(WordListSize) + (includeNumber ? Math.Log2(10.0 * wordCount) : 0);

    private static string[] LoadWordList()
    {
        // Each line is a five-dice code, a tab and the word
        using var stream = typeof(PassphraseGenerator).Assembly.GetManifestResourceStream("eff_large_wordlist.txt")
            ?? throw new InvalidOperationException("The EFF word list isn't embedded in the assembly.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line[(line.IndexOf('\t') + 1)..])
            .ToArray();
    }
}
