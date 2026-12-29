using LockPig.Localization;
using LockPig.Models;
using System.Windows;
using System.Windows.Input;

namespace LockPig.Windows;

public partial class PetLockPromptWindow : Window
{
    public PetLockPromptWindow(LocalizedStrings strings, int remainingPromptDisplays, AppSettings settings, bool allowMonitorOff)
    {
        InitializeComponent();
        TitleText.Text = strings.PetTripleClickPromptTitle;
        string mode = allowMonitorOff && settings.TurnOffMonitorOnLock ? strings.LockAndOff : strings.KeyboardOnly;
        MessageText.Text = mode + Environment.NewLine + string.Format(strings.RecoveryHint, settings.UnlockHotkey)
            + Environment.NewLine + strings.PetHint;
        RemainingText.Text = string.Format(strings.PetTripleClickPromptRemaining, Math.Max(0, remainingPromptDisplays - 1));
        RemainingText.Visibility = remainingPromptDisplays > 1 ? Visibility.Visible : Visibility.Collapsed;
        LockButton.Content = strings.PetTripleClickPromptLock;
        SkipButton.Content = strings.PetTripleClickPromptSkip;
    }

    private void LockButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void SkipButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }
}
