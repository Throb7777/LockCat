using LockPig.Localization;
using LockPig.Models;
using LockPig.Services;
using System.Windows;
using System.Windows.Input;
using Button = System.Windows.Controls.Button;
using System.Windows.Threading;

namespace LockPig.Windows;

public partial class SettingsWindow : Window
{
    private readonly MonitorService _monitor;
    private readonly AppState _state;
    private readonly Func<AppSettings, bool> _saveRequested;
    private readonly Action<PetAppearance> _previewAppearance;
    private readonly DispatcherTimer _testTimer = new() { Interval = TimeSpan.FromSeconds(10) };
    private AppSettings _baseline;
    private AppSettings _draft = new();
    private bool _dirty;
    private LocalizedStrings _strings;
    private bool _initializing = true;

    public SettingsWindow(AppSettings settings, StartupService startup, MonitorService monitor, AppState state,
        Func<AppSettings, bool> saveRequested, Action<PetAppearance> previewAppearance)
    {
        _monitor = monitor;
        _state = state;
        _saveRequested = saveRequested;
        _previewAppearance = previewAppearance;
        _baseline = settings with { StartWithWindows = startup.IsEnabled() };
        _strings = Strings.For(settings.Language);
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        SizeChanged += (_, _) =>
        {
            StatusFrame.Padding = new Thickness(ActualWidth < 945 ? 6 : 36, 9, 10, 9);
            StatusFrame.Margin = ActualWidth < 945
                ? new Thickness(70, 0, 498, 0)
                : new Thickness(82, 0, Math.Max(510, ActualWidth - 570), 0);
        };
        _testTimer.Tick += (_, _) => FinishTest(_strings.TestFailed);
        RestoreControls();
    }

    internal string SelectedTheme => _draft.Theme;
    private string LanguageCode => _draft.Language;

    public void ApplyExternalPetVisible(bool visible)
    {
        _baseline.PetVisible = visible;
        ShowPetSwitch.IsChecked = visible;
        RefreshDirtyState();
    }

    public void ApplyExternalTopmost(bool topmost)
    {
        _baseline.PetAlwaysOnTop = topmost;
        AlwaysOnTopSwitch.IsChecked = topmost;
        RefreshDirtyState();
    }

    private void RestoreControls()
    {
        _initializing = true;
        _testTimer.Stop();
        LockHotkeyEditor.Gesture = _baseline.LockHotkey;
        UnlockHotkeyEditor.Gesture = _baseline.UnlockHotkey;
        ShowPetSwitch.IsChecked = _baseline.PetVisible;
        AlwaysOnTopSwitch.IsChecked = _baseline.PetAlwaysOnTop;
        StartWithWindowsSwitch.IsChecked = _baseline.StartWithWindows;
        TurnOffMonitorSwitch.IsChecked = _baseline.TurnOffMonitorOnLock;
        _draft = _baseline with { };
        Peek.SetCoat(_draft.PetSkin);
        ApplyLanguage();
        _initializing = false;
        RefreshDirtyState();
    }

    private void ApplyLanguage()
    {
        _strings = Strings.For(LanguageCode);
        Title = _strings.SettingsTitle;
        TitleText.Text = Title;
        ShortcutSectionText.Text = _strings.ShortcutSection;
        ShortcutDescriptionText.Text = _strings.ShortcutDescription;
        LockHotkeyLabelText.Text = _strings.LockHotkey;
        UnlockHotkeyLabelText.Text = _strings.UnlockHotkey;
        LockBehaviorSectionText.Text = _strings.LockBehaviorSection;
        TurnOffMonitorText.Text = _strings.TurnOffMonitor;
        TurnOffMonitorDescriptionText.Text = _strings.TurnOffMonitorDescription;
        CatAppearanceSectionText.Text = _strings.CatAppearanceSection;
        ShowPetText.Text = _strings.ShowPet;
        AlwaysOnTopText.Text = _strings.AlwaysOnTop;
        StartupLanguageSectionText.Text = _strings.StartupLanguageSection;
        StartWithWindowsText.Text = _strings.StartWithWindows;
        InterfaceLanguageText.Text = _strings.InterfaceLanguage;
        ThemeText.Text = _strings.Theme;
        MonitorPowerModeValueText.Text = _strings.Advanced;
        TestLabel.Text = _strings.TestKey + "  ›";
        DressLabel.Text = _strings.Dress + "  ›";
        LanguageValueText.Text = LanguageCode switch { "en-US" => "English", "ja-JP" => "日本語", _ => "中文" };
        ThemeValueText.Text = _draft.Theme switch { "light" => _strings.Light, "dark" => _strings.Dark, _ => _strings.Follow };
        foreach (var (button, label) in new[] { (ChineseLanguageButton, "中文"), (EnglishLanguageButton, "English"),
            (JapaneseLanguageButton, "日本語"), (SystemTheme, _strings.Follow), (LightTheme, _strings.Light), (DarkTheme, _strings.Dark) })
        {
            bool selected = (string)button.Tag == LanguageCode || (string)button.Tag == _draft.Theme;
            button.Content = (selected ? "✓  " : "    ") + label;
        }
        CancelButton.Content = _strings.Cancel;
        SaveButton.Content = _strings.SaveChanges;
        LockHotkeyEditor.ApplyLanguage(LanguageCode);
        UnlockHotkeyEditor.ApplyLanguage(LanguageCode);
    }

    public void UpdateStatus()
    {
        bool locked = _state.CurrentState == LockState.Locked;
        HeroSubtitleText.Text = !_state.Ready ? _strings.NotReady
            : locked ? $"{_strings.TrayLockedSuffix}    {_strings.UnlockHotkey}  {_baseline.UnlockHotkey}" : _strings.HeroSubtitle;
        TestButton.IsEnabled = _state.Ready && !locked;
        MonitorModeAnchor.IsEnabled = DressButton.IsEnabled = !locked;
        SaveButton.IsEnabled = !locked && (_dirty || !_state.Ready);
        if (locked)
        {
            FinishTest(_strings.ShortcutDescription);
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e) => UpdateStatus();

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _testTimer.Stop();
        if (!Dispatcher.HasShutdownStarted)
        {
            RestorePreview();
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        MaximizeIcon.Kind = WindowState == WindowState.Maximized ? "WindowRestore" : "WindowMaximize";
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _testTimer.IsEnabled)
        {
            FinishTest(_strings.ShortcutDescription);
            e.Handled = true;
        }
    }

    private void MaximizeRestore_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();

    private void Test_Click(object sender, RoutedEventArgs e)
    {
        ShortcutDescriptionText.Text = $"{_strings.TestHelp}    {_baseline.UnlockHotkey}";
        _testTimer.Stop();
        _testTimer.Start();
    }

    private void FinishTest(string result)
    {
        _testTimer.Stop();
        ShortcutDescriptionText.Text = result;
    }

    public bool HandleShortcut(HotkeyAction action, AppSettings current)
    {
        if (_testTimer.IsEnabled)
        {
            if (action == HotkeyAction.Unlock)
            {
                FinishTest(_strings.TestOk);
            }
            return true;
        }

        var editor = LockHotkeyEditor.IsKeyboardFocusWithin ? LockHotkeyEditor
            : UnlockHotkeyEditor.IsKeyboardFocusWithin ? UnlockHotkeyEditor : null;
        if (editor is null)
        {
            return false;
        }
        editor.Gesture = action == HotkeyAction.Lock ? current.LockHotkey : current.UnlockHotkey;
        RefreshDirtyState();
        return true;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!LockHotkeyEditor.CommitPendingText(out string lockError))
        {
            System.Windows.MessageBox.Show(this, lockError, _strings.LockHotkeyInvalidTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!UnlockHotkeyEditor.CommitPendingText(out string unlockError))
        {
            System.Windows.MessageBox.Show(this, unlockError, _strings.UnlockHotkeyInvalidTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (LockHotkeyEditor.Gesture == UnlockHotkeyEditor.Gesture)
        {
            System.Windows.MessageBox.Show(this, _strings.HotkeyConflictMessage, _strings.HotkeyConflictTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var settings = _draft with
        {
            LockHotkey = LockHotkeyEditor.Gesture,
            UnlockHotkey = UnlockHotkeyEditor.Gesture
        };
        if (!_saveRequested(settings))
        {
            RefreshDirtyState();
            return;
        }
        _baseline = settings with { };
        _draft = settings with { };
        FinishTest(_strings.ShortcutDescription);
        RefreshDirtyState();
        DirtyStateText.Text = _strings.Saved;
    }

    private void RestorePreview()
    {
        if (_draft.Theme != _baseline.Theme) App.ApplyTheme(_baseline.Theme);
        Preview(PetAppearance.From(_baseline));
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        RestorePreview();
        RestoreControls();
    }

    private void SettingsValue_Changed(object? sender, EventArgs e)
    {
        if (_initializing) return;
        _draft.TurnOffMonitorOnLock = TurnOffMonitorSwitch.IsChecked;
        _draft.StartWithWindows = StartWithWindowsSwitch.IsChecked;
        _draft.PetVisible = ShowPetSwitch.IsChecked;
        _draft.PetAlwaysOnTop = AlwaysOnTopSwitch.IsChecked;
        if (sender == ShowPetSwitch || sender == AlwaysOnTopSwitch)
        {
            Preview(PetAppearance.From(_draft));
        }
        RefreshDirtyState();
    }

    private void LanguageAnchor_Click(object sender, RoutedEventArgs e) => LanguagePopup.IsOpen = true;
    private void ThemeAnchor_Click(object sender, RoutedEventArgs e) => ThemePopup.IsOpen = true;

    private void Language_Click(object sender, RoutedEventArgs e)
    {
        LanguagePopup.IsOpen = false;
        _draft.Language = (string)((Button)sender).Tag;
        ApplyLanguage();
        RefreshDirtyState();
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        ThemePopup.IsOpen = false;
        _draft.Theme = (string)((Button)sender).Tag;
        App.ApplyTheme(_draft.Theme);
        ApplyLanguage();
        RefreshDirtyState();
    }

    private void MonitorModeAnchor_Click(object sender, RoutedEventArgs e) => ShowOptions(false);
    private void Dress_Click(object sender, RoutedEventArgs e) => ShowOptions(true);

    public void ShowOptions(bool dress)
    {
        if (_state.CurrentState == LockState.Locked || !IsEnabled || OwnedWindows.Count > 0)
        {
            return;
        }
        FinishTest(_strings.ShortcutDescription);
        var dialog = new OptionsWindow(_draft, dress, _monitor) { Owner = this };
        if (dress)
        {
            // Only the dialog temporarily exposes a hidden or background cat.
            dialog.AppearanceChanged += appearance => Preview(appearance with { Visible = true, Topmost = true });
        }
        try
        {
            if (dialog.ShowDialog() == true)
            {
                _draft = dialog.Result;
                RefreshDirtyState();
            }
        }
        finally
        {
            if (dress && IsVisible) Preview(PetAppearance.From(_draft));
        }
    }

    private void Preview(PetAppearance appearance)
    {
        Peek.SetCoat(appearance.Skin);
        _previewAppearance(appearance);
    }

    private void RefreshDirtyState()
    {
        _dirty = _draft != _baseline || !LockHotkeyEditor.Matches(_baseline.LockHotkey)
            || !UnlockHotkeyEditor.Matches(_baseline.UnlockHotkey);
        DirtyStateText.Text = _dirty ? _strings.UnsavedChanges : _strings.Synced;
        UpdateStatus();
    }
}
