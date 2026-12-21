using BgPasswordGenerator.Core;

namespace BgPasswordGenerator.Tests;

public class GeneratorSettingsTests
{
    [Fact]
    public void RoundTripsThroughJson()
    {
        var settings = new GeneratorSettings
        {
            PasswordLength = 10,
            Symbols = false,
            PassphraseWords = 8,
            PassphraseSeparator = " ",
            PassphraseCapitalize = true,
            PassphraseNumber = true,
            UuidUppercase = true,
            UuidHyphens = false,
            HashOperation = TextOperation.Md5,
            HashUppercase = true,
        };

        var json = settings.ToJson();
        var loaded = GeneratorSettings.FromJson(json);

        Assert.Contains("\"Md5\"", json);
        Assert.Equal(json, loaded.ToJson());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[1, 2]")]
    [InlineData("{\"HashOperation\": \"Rot13\"}")]
    public void FallsBackToDefaultsWhenTheFileIsUnusable(string? json)
    {
        Assert.Equal(new GeneratorSettings().ToJson(), GeneratorSettings.FromJson(json).ToJson());
    }

    [Fact]
    public void ClampsValuesOutOfRange()
    {
        var settings = GeneratorSettings.FromJson("""
            { "PasswordLength": 500, "PassphraseWords": 1, "PassphraseSeparator": "~", "HashOperation": 42 }
            """);

        Assert.Equal(PasswordGenerator.MaxLength, settings.PasswordLength);
        Assert.Equal(PassphraseGenerator.MinWords, settings.PassphraseWords);
        Assert.Equal(PassphraseGenerator.DefaultSeparator, settings.PassphraseSeparator);
        Assert.Equal(TextOperation.Sha256, settings.HashOperation);
    }

    [Fact]
    public void KeepsDefaultsForMissingFields()
    {
        var settings = GeneratorSettings.FromJson("{ \"PasswordLength\": 12 }");

        Assert.Equal(12, settings.PasswordLength);
        Assert.True(settings.Symbols);
        Assert.True(settings.UuidHyphens);
        Assert.Equal(PassphraseGenerator.DefaultWords, settings.PassphraseWords);
    }

    [Fact]
    public void GeneratesPasswordsFromItsOptions()
    {
        var password = new GeneratorSettings { PasswordLength = 12, Symbols = false, Numbers = false }.GeneratePassword();
        Assert.Matches("^[a-zA-Z]{12}$", password);
    }
}
