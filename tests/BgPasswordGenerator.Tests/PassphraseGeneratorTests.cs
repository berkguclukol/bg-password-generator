using BgPasswordGenerator.Core;

namespace BgPasswordGenerator.Tests;

public class PassphraseGeneratorTests
{
    [Fact]
    public void WordListIsTheFullEffLargeList()
    {
        Assert.Equal(7776, PassphraseGenerator.WordListSize);
    }

    [Theory]
    [InlineData(3, "-")]
    [InlineData(6, " ")]
    [InlineData(12, "_")]
    public void UsesTheRequestedWordCountAndSeparator(int words, string separator)
    {
        for (var run = 0; run < 200; run++)
        {
            var passphrase = PassphraseGenerator.Generate(words, separator, capitalize: false, includeNumber: false);
            // Some EFF words contain hyphens, so count with a separator no word uses
            var parts = passphrase.Split(separator);
            if (separator != "-")
            {
                Assert.Equal(words, parts.Length);
            }
            Assert.All(parts, p => Assert.Matches("^[a-z-]+$", p));
        }
    }

    [Fact]
    public void CapitalizesEveryWord()
    {
        var passphrase = PassphraseGenerator.Generate(8, " ", capitalize: true, includeNumber: false);
        Assert.All(passphrase.Split(' '), word => Assert.True(char.IsUpper(word[0]), word));
    }

    [Fact]
    public void AddsExactlyOneDigitToOneWord()
    {
        for (var run = 0; run < 200; run++)
        {
            var parts = PassphraseGenerator.Generate(6, " ", capitalize: false, includeNumber: true).Split(' ');
            Assert.Equal(6, parts.Length);
            Assert.Single(parts, p => char.IsAsciiDigit(p[^1]));
            Assert.Equal(1, string.Concat(parts).Count(char.IsAsciiDigit));
        }
    }

    [Fact]
    public void WordsVaryBetweenRuns()
    {
        var firstWords = Enumerable.Range(0, 200).Select(_ => PassphraseGenerator.Generate(3, " ", false, false).Split(' ')[0]).ToHashSet();
        Assert.True(firstWords.Count > 150, $"Only {firstWords.Count} distinct first words in 200 runs");
    }

    [Theory]
    [InlineData(6, false, 77.55)]
    [InlineData(4, false, 51.70)]
    [InlineData(6, true, 83.46)]
    public void ReportsEntropyInBits(int words, bool number, double expected)
    {
        Assert.Equal(expected, PassphraseGenerator.EntropyBits(words, number), precision: 2);
    }
}
