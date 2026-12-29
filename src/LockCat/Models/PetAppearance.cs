namespace LockPig.Models;

// A value snapshot: live edits must never mutate the settings used by SavePreferences.
public readonly record struct PetAppearance(
    string Skin, int Size, double Opacity, bool Quiet, bool Visible, bool Topmost)
{
    public static PetAppearance From(AppSettings settings) => new(
        settings.PetSkin, settings.PetSize, settings.PetOpacity,
        settings.QuietMode, settings.PetVisible, settings.PetAlwaysOnTop);
}
