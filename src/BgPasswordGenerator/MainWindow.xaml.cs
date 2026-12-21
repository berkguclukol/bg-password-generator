using BgPasswordGenerator.Core;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;

namespace BgPasswordGenerator;

public sealed partial class MainWindow : Window
{
    private const int WindowWidth = 640;
    private const int WindowHeight = 660;
    private const double PasswordFontSize = 26;
    private const double UuidFontSize = 18;
    private const double PassphraseFontSize = 18;
    private const int PassphraseMaxLines = 3;
    private const double HashFontSize = 14;
    private const int HashMaxLines = 6;
    private static readonly TimeSpan CopiedNoticeDuration = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);

    private readonly ClipboardGuard _clipboard;
    private readonly AppUpdater _updater = AppUpdater.FromGitHub();
    private readonly DispatcherTimer _copiedNoticeTimer = new() { Interval = CopiedNoticeDuration };
    private readonly GeneratorSettings _settings;
    // Dragging a slider changes the options many times a second, so saving waits for a pause
    private readonly DispatcherTimer _saveTimer = new() { Interval = SaveDelay };
    private bool _clipboardCheckedOnClose;

    internal MainWindow(ClipboardGuard clipboard, GeneratorSettings settings)
    {
        _clipboard = clipboard;
        _settings = settings;
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "icon.ico"));
        SizeWindow();
        var version = typeof(MainWindow).Assembly.GetName().Version?.ToString(3);
        VersionText.Text = $"v{version}";
        AboutVersionText.Text = $"Version {version}";

        LengthSlider.Minimum = PasswordGenerator.MinLength;
        LengthSlider.Maximum = PasswordGenerator.MaxLength;
        WordsSlider.Minimum = PassphraseGenerator.MinWords;
        WordsSlider.Maximum = PassphraseGenerator.MaxWords;
        SeparatorBox.ItemsSource = PassphraseGenerator.Separators.Select(s => s.Label).ToList();
        ShowSettings();
        UpdateLengthText();
        UpdateWordsText();

        // Subscribed after ShowSettings so loading the saved options doesn't count as a change
        LengthSlider.ValueChanged += (_, _) => { UpdateLengthText(); OnOptionChanged(); };
        WordsSlider.ValueChanged += (_, _) => { UpdateWordsText(); OnOptionChanged(); };
        foreach (var toggle in new[] { UppercaseToggle, LowercaseToggle, NumbersToggle, SymbolsToggle, CapitalizeToggle, PassphraseNumberToggle, UuidUppercaseToggle, UuidHyphensToggle })
        {
            toggle.Toggled += (_, _) => OnOptionChanged();
        }
        SeparatorBox.SelectionChanged += (_, _) => OnOptionChanged();
        _saveTimer.Tick += (_, _) => SaveSettings();

        ModeSelector.SelectionChanged += (_, _) => ApplyMode();
        HashInput.TextChanged += (_, _) => Render();
        HashOperation.SelectionChanged += (_, _) => { OnOptionChanged(); Render(); };
        HashUppercaseToggle.Toggled += (_, _) => { OnOptionChanged(); Render(); };

        _copiedNoticeTimer.Tick += (_, _) =>
        {
            _copiedNoticeTimer.Stop();
            CopiedInfoBar.IsOpen = false;
        };
        AppWindow.Closing += OnClosing;

        ApplyMode();
        _ = CheckForUpdatesAsync(userInitiated: false);
    }

    /// <summary>Shows the Hash / Base64 tab and puts the cursor in its text box.</summary>
    public void ShowHash()
    {
        ModeSelector.SelectedItem = HashModeItem;
        HashInput.Focus(FocusState.Programmatic);
    }

    /// <summary>Restores the window if it's minimized and brings it to the front.</summary>
    public void BringToFront()
    {
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
        {
            presenter.Restore();
        }
        Activate();
        SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
    }

    private bool IsPassphraseMode => ModeSelector.SelectedItem == PassphraseModeItem;

    private bool IsUuidMode => ModeSelector.SelectedItem == UuidModeItem;

    private bool IsHashMode => ModeSelector.SelectedItem == HashModeItem;

    private bool IsAboutMode => ModeSelector.SelectedItem == AboutModeItem;

    private static Visibility VisibleIf(bool condition) => condition ? Visibility.Visible : Visibility.Collapsed;

    private void SizeWindow()
    {
        // AppWindow works in physical pixels, so scale the logical size by the monitor DPI
        var scale = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96.0;
        var width = (int)(WindowWidth * scale);
        var height = (int)(WindowHeight * scale);
        AppWindow.Resize(new SizeInt32(width, height));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = width;
            presenter.PreferredMinimumHeight = height;
        }
    }

    private void ApplyMode()
    {
        GeneratorPanel.Visibility = VisibleIf(!IsAboutMode);
        AboutPanel.Visibility = VisibleIf(IsAboutMode);
        if (IsAboutMode)
        {
            return;
        }

        var passphrase = IsPassphraseMode;
        var uuid = IsUuidMode;
        var hash = IsHashMode;
        PasswordOptions.Visibility = VisibleIf(!passphrase && !uuid && !hash);
        PassphraseOptions.Visibility = VisibleIf(passphrase);
        UuidOptions.Visibility = VisibleIf(uuid);
        HashOptions.Visibility = VisibleIf(hash);
        // Hash results follow the input, so there's nothing to generate
        GenerateButton.Visibility = VisibleIf(!hash);
        RegenerateButton.Visibility = VisibleIf(!hash);
        OptionsTitle.Text = hash ? "Hash or encode text."
            : uuid ? "Customize your UUID."
            : passphrase ? "Customize your passphrase."
            : "Customize your password.";
        GenerateButtonText.Text = uuid ? "Generate UUID" : passphrase ? "Generate Passphrase" : "Generate Password";
        // UUIDs and passphrases don't fit at the password size, and passphrases and hash results can wrap
        ResultText.FontSize = hash ? HashFontSize : passphrase ? PassphraseFontSize : uuid ? UuidFontSize : PasswordFontSize;
        ResultText.TextWrapping = hash || passphrase ? TextWrapping.Wrap : TextWrapping.NoWrap;
        ResultText.MaxLines = hash ? HashMaxLines : passphrase ? PassphraseMaxLines : 0;
        ResultText.IsTextSelectionEnabled = hash;
        CopiedInfoBar.IsOpen = false;
        Render();
    }

    private void UpdateLengthText() => LengthText.Text = $"Password length : {(int)LengthSlider.Value}";

    private void UpdateWordsText() => WordsText.Text = $"Words : {(int)WordsSlider.Value}";

    private string SelectedSeparator => PassphraseGenerator.Separators[Math.Max(SeparatorBox.SelectedIndex, 0)].Value;

    private void ShowSettings()
    {
        LengthSlider.Value = _settings.PasswordLength;
        UppercaseToggle.IsOn = _settings.Uppercase;
        LowercaseToggle.IsOn = _settings.Lowercase;
        NumbersToggle.IsOn = _settings.Numbers;
        SymbolsToggle.IsOn = _settings.Symbols;
        WordsSlider.Value = _settings.PassphraseWords;
        SeparatorBox.SelectedIndex = PassphraseGenerator.Separators.ToList().FindIndex(s => s.Value == _settings.PassphraseSeparator);
        CapitalizeToggle.IsOn = _settings.PassphraseCapitalize;
        PassphraseNumberToggle.IsOn = _settings.PassphraseNumber;
        UuidUppercaseToggle.IsOn = _settings.UuidUppercase;
        UuidHyphensToggle.IsOn = _settings.UuidHyphens;
        HashOperation.SelectedIndex = (int)_settings.HashOperation;
        HashUppercaseToggle.IsOn = _settings.HashUppercase;
    }

    private void OnOptionChanged()
    {
        _settings.PasswordLength = (int)LengthSlider.Value;
        _settings.Uppercase = UppercaseToggle.IsOn;
        _settings.Lowercase = LowercaseToggle.IsOn;
        _settings.Numbers = NumbersToggle.IsOn;
        _settings.Symbols = SymbolsToggle.IsOn;
        _settings.PassphraseWords = (int)WordsSlider.Value;
        _settings.PassphraseSeparator = SelectedSeparator;
        _settings.PassphraseCapitalize = CapitalizeToggle.IsOn;
        _settings.PassphraseNumber = PassphraseNumberToggle.IsOn;
        _settings.UuidUppercase = UuidUppercaseToggle.IsOn;
        _settings.UuidHyphens = UuidHyphensToggle.IsOn;
        _settings.HashOperation = (TextOperation)HashOperation.SelectedIndex;
        _settings.HashUppercase = HashUppercaseToggle.IsOn;
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void SaveSettings()
    {
        _saveTimer.Stop();
        SettingsStore.Save(_settings);
    }

    private void Render()
    {
        if (IsHashMode)
        {
            RenderHash();
            return;
        }

        if (IsPassphraseMode)
        {
            var words = (int)WordsSlider.Value;
            ResultText.Text = PassphraseGenerator.Generate(words, SelectedSeparator, CapitalizeToggle.IsOn, PassphraseNumberToggle.IsOn);
            DetailText.Text = $"About {PassphraseGenerator.EntropyBits(words, PassphraseNumberToggle.IsOn):0} bits of entropy · {words} words from the EFF word list";
            return;
        }

        if (IsUuidMode)
        {
            ResultText.Text = UuidGenerator.Generate(UuidUppercaseToggle.IsOn, UuidHyphensToggle.IsOn);
            DetailText.Text = "Random UUID (version 4)";
            return;
        }

        ResultText.Text = PasswordGenerator.Generate(
            (int)LengthSlider.Value,
            LowercaseToggle.IsOn,
            UppercaseToggle.IsOn,
            NumbersToggle.IsOn,
            SymbolsToggle.IsOn);
        DetailText.Text = $"Strength: {PasswordStrength.Evaluate(ResultText.Text)}";
    }

    private void RenderHash()
    {
        var operation = (TextOperation)HashOperation.SelectedIndex;
        HashUppercaseToggle.Visibility = VisibleIf(TextTransform.IsHash(operation));
        DetailText.Text = TextTransform.Note(operation);

        // An empty box shows nothing rather than the hash of an empty string
        if (HashInput.Text.Length == 0)
        {
            ResultText.Text = string.Empty;
            return;
        }

        try
        {
            ResultText.Text = TextTransform.Apply(operation, HashInput.Text, HashUppercaseToggle.IsOn);
        }
        catch (FormatException)
        {
            ResultText.Text = string.Empty;
            DetailText.Text = TextTransform.InvalidBase64Message;
        }
    }

    private void OnGenerateClick(object sender, RoutedEventArgs e) => Render();

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        if (ResultText.Text.Length == 0)
        {
            return;
        }

        // UUIDs aren't secrets, so they're copied normally instead of being hidden from history and cleared.
        // Hash and Base64 results stay guarded because they come from text that may be secret.
        if (IsUuidMode)
        {
            ClipboardGuard.CopyPlain(ResultText.Text);
            CopiedInfoBar.Message = "Copied to the clipboard.";
        }
        else
        {
            _ = _clipboard.Copy(ResultText.Text);
            CopiedInfoBar.Message = "Copied to the clipboard. It will be cleared in 30 seconds.";
        }
        CopiedInfoBar.IsOpen = true;
        _copiedNoticeTimer.Stop();
        _copiedNoticeTimer.Start();
    }

    // The startup check stays silent; a check from the About page reports every outcome
    private async Task CheckForUpdatesAsync(bool userInitiated)
    {
        if (!_updater.CanUpdate)
        {
            if (userInitiated)
            {
                UpdateStatusText.Text = "Updates are available for installed copies only.";
            }
            return;
        }

        if (userInitiated)
        {
            CheckUpdatesButton.IsEnabled = false;
            UpdateStatusText.Text = "Checking for updates…";
        }
        try
        {
            var version = await _updater.CheckAsync();
            if (version is null)
            {
                if (userInitiated)
                {
                    UpdateStatusText.Text = "You're using the latest version.";
                }
                return;
            }
            UpdateInfoBar.Message = $"Version {version} is available.";
            UpdateInfoBar.IsOpen = true;
            if (userInitiated)
            {
                UpdateStatusText.Text = $"Version {version} is available.";
            }
        }
        catch (Exception)
        {
            // Offline or GitHub unreachable: the generator works fine without updates
            if (userInitiated)
            {
                UpdateStatusText.Text = "Couldn't reach GitHub. Check your connection and try again.";
            }
        }
        finally
        {
            CheckUpdatesButton.IsEnabled = true;
        }
    }

    private async void OnCheckUpdatesClick(object sender, RoutedEventArgs e) =>
        await CheckForUpdatesAsync(userInitiated: true);

    private async void OnUpdateClick(object sender, RoutedEventArgs e)
    {
        UpdateButton.IsEnabled = false;
        UpdateInfoBar.IsClosable = false;
        try
        {
            await _updater.DownloadAsync(progress =>
                DispatcherQueue.TryEnqueue(() => UpdateInfoBar.Message = $"Downloading update… {progress}%"));
            _updater.ApplyAndRestart();
        }
        catch (Exception ex)
        {
            UpdateInfoBar.Severity = InfoBarSeverity.Error;
            UpdateInfoBar.Title = "Update failed";
            UpdateInfoBar.Message = ex.Message;
            UpdateInfoBar.IsClosable = true;
            UpdateButton.IsEnabled = true;
        }
    }

    // Clipboard reads are async, so hold the close until the check finishes, then close again
    private async void OnClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_saveTimer.IsEnabled)
        {
            SaveSettings();
        }
        if (!_clipboard.HasCopied || _clipboardCheckedOnClose)
        {
            return;
        }
        args.Cancel = true;
        _clipboardCheckedOnClose = true;
        await _clipboard.ClearLastCopiedIfStillThereAsync();
        Close();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint hwnd);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint hwnd);
}
