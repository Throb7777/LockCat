using LockPig.Localization;
using LockPig.Models;
using LockPig.Services;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace LockPig.Windows;

public partial class OptionsWindow : Window
{
    private readonly LocalizedStrings _strings;
    private readonly MonitorService _monitor;
    private readonly bool _dress;
    private readonly DispatcherTimer _previewTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly Dictionary<string, BitmapSource> _poses = [];
    private IReadOnlyList<MonitorCapability> _displays = [];
    private bool _loading = true;
    private bool _closed;

    public event Action<PetAppearance>? AppearanceChanged;
    public AppSettings Result { get; private set; }

    public OptionsWindow(AppSettings settings, bool dress, MonitorService monitor)
    {
        _strings = Strings.For(settings.Language);
        Result = settings;
        _monitor = monitor;
        _dress = dress;
        InitializeComponent();
        DataContext = _strings;
        Title = dress ? _strings.Dress : _strings.MonitorTitle;
        Width = Math.Min(dress ? 920 : 860, SystemParameters.WorkArea.Width);
        Height = Math.Min(dress ? 764 : 724, SystemParameters.WorkArea.Height);
        DressPanel.Visibility = ResetButton.Visibility = dress ? Visibility.Visible : Visibility.Collapsed;
        WindowButtons.Visibility = dress ? Visibility.Collapsed : Visibility.Visible;
        StateChanged += (_, _) => MaximizeIcon.Kind = WindowState == WindowState.Maximized ? "WindowRestore" : "WindowMaximize";
        MonitorPanel.Visibility = dress ? Visibility.Collapsed : Visibility.Visible;
        if (dress)
        {
            var faces = Sheet("coat-faces.png");
            OrangeFace.Source = new CroppedBitmap(faces, new Int32Rect(72,135,600,450));
            BlackFace.Source = new CroppedBitmap(faces, new Int32Rect(786,135,600,450));
            TuxedoFace.Source = new CroppedBitmap(faces, new Int32Rect(1500,135,600,450));
            ShowDress(settings);
            _previewTimer.Tick += (_, _) =>
            {
                bool idle = _previewTimer.Interval.TotalSeconds >= 1;
                ShowPose(idle ? "wave" : "idle");
                _previewTimer.Interval = TimeSpan.FromMilliseconds(idle ? 650 : 4200);
            };
            QuietSwitch.CheckedChanged += (_, _) => UpdatePreview();
        }
        else
        {
            var icons = Sheet("monitor-icons.png");
            PowerIcon.Source = new CroppedBitmap(icons, new Int32Rect(129,127,468,462));
            SearchIcon.Source = new CroppedBitmap(icons, new Int32Rect(852,127,468,462));
            Resources["DisplayIcon"] = new CroppedBitmap(icons, new Int32Rect(1613,194,395,344));
            (settings.MonitorPowerMode == MonitorPowerMode.HardwareDdc ? Hardware : WindowsMode).IsChecked = true;
        }
        _loading = false;
    }

    private static BitmapImage Sheet(string name) =>
        new(new Uri($"pack://application:,,,/LockCat;component/Assets/Pixel/{name}"));

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_dress)
        {
            UpdatePreview();
        }
        else
        {
            await DetectAsync();
        }
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _closed = true;
        _previewTimer.Stop();
    }

    private string Coat => Black.IsChecked == true ? "black" : Tuxedo.IsChecked == true ? "tuxedo" : "orange";
    private int SizePercent => Large.IsChecked == true ? 125 : Small.IsChecked == true ? 75 : 100;

    private void ShowDress(AppSettings settings)
    {
        _loading = true;
        (settings.PetSkin switch { "black" => Black, "tuxedo" => Tuxedo, _ => Orange }).IsChecked = true;
        (settings.PetSize switch { 75 => Small, 125 => Large, _ => Medium }).IsChecked = true;
        PetOpacitySlider.Value = settings.PetOpacity * 100;
        QuietSwitch.IsChecked = settings.QuietMode;
        _loading = false;
    }

    private void Preview_Changed(object sender, RoutedEventArgs e) => UpdatePreview();

    private PetAppearance ReadAppearance() => new(Coat, SizePercent, PetOpacitySlider.Value / 100,
        QuietSwitch.IsChecked, Result.PetVisible, Result.PetAlwaysOnTop);

    private void UpdatePreview()
    {
        if (_loading) return;
        var appearance = ReadAppearance();
        OpacityValue.Text = $"{PetOpacitySlider.Value:0}%";
        PetPreview.Opacity = appearance.Opacity;
        PetPreview.Height = Math.Min(217, 1.86 * appearance.Size);
        ShowPose("idle");
        _previewTimer.IsEnabled = !appearance.Quiet;
        AppearanceChanged?.Invoke(appearance);
    }

    private void ShowPose(string pose)
    {
        string key = Coat + pose;
        if (!_poses.TryGetValue(key, out var source))
        {
            var image = new BitmapImage(new Uri($"pack://application:,,,/LockCat;component/Assets/Cat/Sprites/cat-{pose}.png"));
            source = Controls.PixelArtwork.ApplyCoat(image, Coat);
            _poses.Add(key, source);
        }
        PetPreview.Source = source;
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        ShowDress(new AppSettings());
        UpdatePreview();
    }

    private void Power_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loading && _displays.Count > 0) UpdateSummary();
    }

    private void UpdateSummary()
    {
        Summary.Text = WindowsMode.IsChecked == true || _displays.Any(d => !d.SupportsPowerMode)
            ? _strings.AllWindows : _strings.AllHardware;
        Summary.ToolTip = $"{_strings.LastCommand}    {_monitor.LastResult}";
    }

    private async void Detect_Click(object sender, RoutedEventArgs e) => await DetectAsync();

    private async Task DetectAsync()
    {
        DetectMonitorButton.IsEnabled = false;
        _displays = [];
        Displays.ItemsSource = null;
        Summary.Text = _strings.Detecting;
        try
        {
            var displays = await _monitor.DetectAsync();
            if (_closed) return;
            _displays = displays;
            Displays.ItemsSource = displays.Select((d, index) => new
            {
                Name = $"{_strings.Displays} {index + 1}  {d.Model}",
                Details = d.Description,
                Supported = d.SupportsPowerMode,
                Status = d.SupportsPowerMode ? _strings.Supported : _strings.Fallback
            }).ToArray();
            if (displays.Count == 0) Summary.Text = _strings.MonitorUnavailable;
            else UpdateSummary();
        }
        catch (Exception ex)
        {
            Summary.Text = ex.Message;
        }
        finally
        {
            DetectMonitorButton.IsEnabled = true;
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Done_Click(object sender, RoutedEventArgs e)
    {
        if (_dress)
        {
            var appearance = ReadAppearance();
            Result = Result with
            {
                PetOpacity = appearance.Opacity,
                PetSize = appearance.Size,
                PetSkin = appearance.Skin,
                QuietMode = appearance.Quiet
            };
        }
        else
        {
            var mode = Hardware.IsChecked == true ? MonitorPowerMode.HardwareDdc : MonitorPowerMode.WindowsPowerMessage;
            Result = Result with { MonitorPowerMode = mode };
        }
        DialogResult = true;
    }
}
