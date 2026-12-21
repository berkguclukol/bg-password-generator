using System.Text.Json;
using System.Text.Json.Serialization;

namespace BgPasswordGenerator.Core;

/// <summary>
/// The options the apps remember between runs. None of them is secret: generated values and the text
/// typed on the Hash / Base64 tab are never part of it.
/// </summary>
public sealed class GeneratorSettings
{
    public int PasswordLength { get; set; } = PasswordGenerator.DefaultLength;
    public bool Uppercase { get; set; } = true;
    public bool Lowercase { get; set; } = true;
    public bool Numbers { get; set; } = true;
    public bool Symbols { get; set; } = true;

    public int PassphraseWords { get; set; } = PassphraseGenerator.DefaultWords;
    public string PassphraseSeparator { get; set; } = PassphraseGenerator.DefaultSeparator;
    public bool PassphraseCapitalize { get; set; }
    public bool PassphraseNumber { get; set; }

    public bool UuidUppercase { get; set; }
    public bool UuidHyphens { get; set; } = true;

    public TextOperation HashOperation { get; set; } = TextOperation.Sha256;
    public bool HashUppercase { get; set; }

    public string GeneratePassword() => PasswordGenerator.Generate(PasswordLength, Lowercase, Uppercase, Numbers, Symbols);

    public string ToJson() => JsonSerializer.Serialize(this, SettingsJsonContext.Default.GeneratorSettings);

    /// <summary>Never throws: a missing, damaged or hand-edited file falls back to defaults where needed.</summary>
    public static GeneratorSettings FromJson(string? json)
    {
        GeneratorSettings? settings = null;
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                settings = JsonSerializer.Deserialize(json, SettingsJsonContext.Default.GeneratorSettings);
            }
            catch (JsonException)
            {
            }
        }
        return (settings ?? new GeneratorSettings()).Normalized();
    }

    private GeneratorSettings Normalized()
    {
        PasswordLength = Math.Clamp(PasswordLength, PasswordGenerator.MinLength, PasswordGenerator.MaxLength);
        PassphraseWords = Math.Clamp(PassphraseWords, PassphraseGenerator.MinWords, PassphraseGenerator.MaxWords);
        if (!PassphraseGenerator.Separators.Any(s => s.Value == PassphraseSeparator))
        {
            PassphraseSeparator = PassphraseGenerator.DefaultSeparator;
        }
        if (!Enum.IsDefined(HashOperation))
        {
            HashOperation = TextOperation.Sha256;
        }
        return this;
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(GeneratorSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
