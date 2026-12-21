using BgPasswordGenerator.Core;
using Velopack.Locators;

namespace BgPasswordGenerator;

/// <summary>
/// Reads and writes <see cref="GeneratorSettings"/> as settings.json. Installed and portable copies keep it
/// in their own root folder, so uninstalling or deleting a portable folder takes the settings with it.
/// </summary>
internal static class SettingsStore
{
    private static readonly Lazy<string> FilePath = new(() => Path.Combine(Folder(), "settings.json"));

    public static GeneratorSettings Load()
    {
        try
        {
            return GeneratorSettings.FromJson(File.Exists(FilePath.Value) ? File.ReadAllText(FilePath.Value) : null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new GeneratorSettings();
        }
    }

    public static void Save(GeneratorSettings settings)
    {
        try
        {
            // Write then rename, so a crash mid-write can't leave a half-written file behind
            var temporary = FilePath.Value + ".tmp";
            File.WriteAllText(temporary, settings.ToJson());
            File.Move(temporary, FilePath.Value, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not being able to remember options shouldn't stop the app
        }
    }

    private static string Folder()
    {
        try
        {
            var locator = VelopackLocator.Current;
            if (locator.CurrentlyInstalledVersion is not null && !string.IsNullOrEmpty(locator.RootAppDir))
            {
                return locator.RootAppDir;
            }
        }
        catch (Exception)
        {
            // Not installed through Velopack (a development build), so there's no root folder to ask for
        }
        return AppContext.BaseDirectory;
    }
}
