using LockPig.Localization;
using LockPig.Models;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using WpfMouseEventArgs = System.Windows.Input.MouseEventArgs;
using WpfPoint = System.Windows.Point;

namespace LockPig.Windows;

public partial class PetWindow : Window
{
    private const int FrameMilliseconds = 125;
    private const double DragThreshold = 5;
    private const int PoseTransitionMilliseconds = 170;

    private readonly AppState _appState;
    private readonly Action? _settingsRequested;
    private readonly Action? _hidePetRequested;
    private readonly Action? _exitRequested;
    private readonly Func<bool>? _tripleClickLockRequested;
    private readonly DispatcherTimer _animationTimer = new();
    private readonly DispatcherTimer _singleClickTimer = new();
    private Dictionary<PetPose, ImageSource> _sprites = [];
    private AppSettings _settings;
    private PetAppearance _appearance;
    private WpfPoint? _scaleAnchor;
    private readonly Dictionary<string, Dictionary<PetPose, ImageSource>> _coats = [];
    public event Action<bool>? TopmostRequested;
    public event Action<double, double>? PositionChanged;
    private readonly Random _random = new();
    private readonly Dictionary<PetAction, DateTime> _cooldowns = [];
    private readonly Queue<DateTime> _keyboardActivity = [];

    private PetAction _currentAction = PetAction.Idle;
    private PetPriority _currentPriority = PetPriority.Idle;
    private PetPose _currentPose = PetPose.Idle;
    private DateTime _actionStartedAt = DateTime.MinValue;
    private DateTime _actionEndsAt = DateTime.MinValue;
    private DateTime _lastUserActivity = DateTime.UtcNow;
    private DateTime _nextRandomActionAt = DateTime.UtcNow.AddSeconds(5);
    private DateTime _effectEndsAt = DateTime.MinValue;
    private DateTime _bubbleEndsAt = DateTime.MinValue;
    private DateTime _nextHoverHeartAt = DateTime.MinValue;
    private DateTime _nextTypingReactionAt = DateTime.MinValue;
    private WpfPoint _dragStartInWindow;
    private WpfPoint _dragStartOnScreen;
    private int _frame;
    private bool _isPointerDown;
    private bool _isDragging;
    private bool _isAnimationPaused;
    private bool _closed;
    private LocalizedStrings _strings;

    public PetWindow(
        AppState appState,
        AppSettings settings,
        Action? settingsRequested = null,
        Action? hidePetRequested = null,
        Action? exitRequested = null,
        Func<bool>? tripleClickLockRequested = null)
    {
        InitializeComponent();
        _appState = appState;
        _settingsRequested = settingsRequested;
        _hidePetRequested = hidePetRequested;
        _exitRequested = exitRequested;
        _tripleClickLockRequested = tripleClickLockRequested;
        ApplySettings(settings);

        Loaded += OnLoaded;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaysChanged;
        Closed += (_, _) =>
        {
            _closed = true;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaysChanged;
            _animationTimer.Stop();
            _singleClickTimer.Stop();
        };

        _singleClickTimer.Interval = TimeSpan.FromMilliseconds(220);
        _singleClickTimer.Tick += (_, _) =>
        {
            _singleClickTimer.Stop();
            PlayClickResponse();
        };

        _animationTimer.Interval = TimeSpan.FromMilliseconds(FrameMilliseconds);
        _animationTimer.Tick += (_, _) => Animate();
        _animationTimer.Start();
    }

    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(_settings), nameof(_strings))]
    public void ApplySettings(AppSettings settings)
    {
        _settings = settings;
        _strings = Strings.For(settings.Language);
        ApplyAppearance(PetAppearance.From(settings));
        _scaleAnchor = null;
        UpdateMenuText();
    }

    public event Action? DressRequested;

    internal void PreviewAppearance(PetAppearance appearance)
    {
        if (_closed || Dispatcher.HasShutdownStarted) return;
        bool topmostChanged = Topmost != appearance.Topmost;
        ApplyAppearance(appearance);
        if (topmostChanged) UpdateMenuText();
        if (appearance.Visible == IsVisible) return;
        if (appearance.Visible)
        {
            ShowActivated = false;
            Show();
        }
        else
        {
            Hide();
        }
    }

    private void ApplyAppearance(PetAppearance next)
    {
        if (next.Skin != _appearance.Skin)
        {
            if (!_coats.TryGetValue(next.Skin, out var sprites))
            {
                sprites = LoadSprites(next.Skin);
                _coats.Add(next.Skin, sprites);
            }
            _sprites = sprites;
            CatSprite.Source = sprites[_currentPose];
        }
        if (next.Size != _appearance.Size) ResizeCat(next.Size);
        if (next.Quiet && !_appearance.Quiet && _appState.CurrentState == LockState.Normal)
        {
            if (_currentPriority == PetPriority.Random && !_isAnimationPaused) ReturnToIdle();
            SpeechBubble.Visibility = Visibility.Collapsed;
            EffectText.Opacity = 0;
            ShowSparkles(0);
        }
        _appearance = next;
        Opacity = Math.Clamp(next.Opacity, 0.2, 1.0);
        if (Topmost != next.Topmost) Topmost = next.Topmost;
    }

    // The sprite's feet sit 12 DIPs above the bottom of the 180 x 178 canvas.
    private WpfPoint Feet => new(Left + Width / 2, Top + Height * 166 / 178);

    private void ResizeCat(int percent)
    {
        if (IsLoaded) _scaleAnchor ??= Feet;
        double scale = percent / 100.0;
        RootLayer.LayoutTransform = new ScaleTransform(scale, scale);
        Width = 180 * scale;
        Height = 178 * scale;
        if (_scaleAnchor is WpfPoint anchor)
        {
            Left = anchor.X - Width / 2;
            Top = anchor.Y - 166 * scale;
            KeepNearWorkArea();
        }
    }

    private void ReportPosition()
    {
        _scaleAnchor = null;
        // A drag persists independently of an unsaved size preview.
        double savedScale = _settings.PetSize / 100.0;
        PositionChanged?.Invoke(Feet.X - 90 * savedScale, Feet.Y - 166 * savedScale);
    }

    private void UpdateMenuText()
    {
        if (PetMenuLockText is null)
        {
            return;
        }

        bool locked = _appState.CurrentState == LockState.Locked;
        PetMenuLockText.Text = locked
            ? $"{_strings.TrayUnlock}    {_settings.UnlockHotkey}"
            : _strings.PetMenuLockNow;
        DressButton.Visibility = PauseAnimationButton.Visibility = TopmostButton.Visibility =
            HidePetButton.Visibility = OptionsDivider.Visibility = locked ? Visibility.Collapsed : Visibility.Visible;
        DressText.Text = _strings.Dress;
        PetMenuSettingsText.Text = _strings.PetMenuOpenSettings;
        PauseAnimationText.Text = _isAnimationPaused ? _strings.PetMenuResumeAnimation : _strings.PetMenuPauseAnimation;
        TopmostText.Text = Topmost ? _strings.PetMenuAlwaysOnTopChecked : _strings.PetMenuAlwaysOnTop;
        PetMenuHideText.Text = _strings.PetMenuHidePet;
        PetMenuExitText.Text = _strings.PetMenuExit;
    }

    public void SetMood(PetMood mood)
    {
        UpdateMenuText();
        switch (mood)
        {
            case PetMood.Locked:
                if (_isAnimationPaused || _currentAction == PetAction.LockIntro)
                {
                    StartGuard();
                }
                else
                {
                    StartAction(PetAction.LockFeedback, PetPriority.System, TimeSpan.FromMilliseconds(900), _strings.PetBubbleGuard, "LOCK");
                }

                break;
            case PetMood.Recovered:
                StartAction(PetAction.UnlockWake, PetPriority.System, TimeSpan.FromMilliseconds(1500), _strings.PetBubbleRecovered, "OPEN");
                break;
            case PetMood.Dragging:
                StartAction(PetAction.Dragging, PetPriority.System, TimeSpan.FromMinutes(10), _strings.PetBubbleDragging, string.Empty);
                break;
            case PetMood.Clicked:
                PlayClickResponse();
                break;
            default:
                ReturnToIdle();
                break;
        }
    }

    public void NotifySettingsOpened()
    {
        MarkUserActivity();
        StartAction(PetAction.Wave, PetPriority.Context, TimeSpan.FromMilliseconds(1300), _strings.PetBubbleSettings, "!");
    }

    public void NotifySettingsSaved()
    {
        MarkUserActivity();
        StartAction(PetAction.SaveSuccess, PetPriority.Context, TimeSpan.FromMilliseconds(1300), _strings.PetBubbleSaved, "✓");
    }

    public void NotifyKeyboardActivity()
    {
        if (_appState.CurrentState == LockState.Locked || _appearance.Quiet || !IsVisible)
        {
            return;
        }

        DateTime now = DateTime.UtcNow;
        _lastUserActivity = now;
        _keyboardActivity.Enqueue(now);

        while (_keyboardActivity.Count > 0 && now - _keyboardActivity.Peek() > TimeSpan.FromSeconds(12))
        {
            _keyboardActivity.Dequeue();
        }

        if (_keyboardActivity.Count >= 30
            && now - _keyboardActivity.Peek() >= TimeSpan.FromSeconds(8)
            && now >= _nextTypingReactionAt
            && _currentPriority <= PetPriority.Random)
        {
            _nextTypingReactionAt = now.AddSeconds(90);
            _keyboardActivity.Clear();
            StartAction(PetAction.Typing, PetPriority.Context, TimeSpan.FromMilliseconds(1800), _strings.PetBubbleTyping, "*");
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        if (_settings.PetLeft is double left && _settings.PetTop is double top)
        {
            double delta = (_settings.PetSize - _appearance.Size) / 100.0;
            Left = left + 90 * delta;
            Top = top + 166 * delta;
            KeepNearWorkArea();
            return;
        }
        PlaceOnPrimaryScreen();
    }

    private void OnDisplaysChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() =>
        {
            if (IsLoaded)
            {
                KeepNearWorkArea();
            }
        });

    public void ResetPosition()
    {
        PlaceOnPrimaryScreen();
        ReportPosition();
    }

    private void PlaceOnPrimaryScreen()
    {
        Left = SystemParameters.WorkArea.Right - Width - 28;
        Top = SystemParameters.WorkArea.Bottom - Height - 28;
    }

    private void Animate()
    {
        _frame++;
        UpdateTimedChrome();

        if (_isAnimationPaused)
        {
            return;
        }

        if (_currentAction == PetAction.Guard && _appState.CurrentState == LockState.Normal)
        {
            ReturnToIdle();
        }

        if (_currentAction == PetAction.Idle && !_appearance.Quiet && IsVisible)
        {
            UpdateMouseProximity();
            MaybeStartRandomAction();
        }

        UpdateActionVisual();

        if (_currentAction != PetAction.Idle && DateTime.UtcNow >= _actionEndsAt)
        {
            CompleteAction();
        }
    }

    private void UpdateActionVisual()
    {
        CatScale.ScaleX = 1;
        CatScale.ScaleY = 1;
        GroundShadow.Opacity = 0.14;

        switch (_currentAction)
        {
            case PetAction.Idle:
                ApplyPose(PetPose.Idle);
                CatTranslate.Y = _frame % 16 < 8 ? 0 : -1;
                CatScale.ScaleY = _frame % 24 < 12 ? 1 : 0.99;
                break;
            case PetAction.LookLeft:
                ApplyPoseWithTransition(PetPose.Idle);
                CatTranslate.X = -2;
                CatTranslate.Y = -1;
                break;
            case PetAction.LookRight:
                ApplyPoseWithTransition(PetPose.Idle);
                CatTranslate.X = 2;
                CatTranslate.Y = -1;
                break;
            case PetAction.EarWiggle:
                ApplyPoseWithTransition(PetPose.Idle);
                CatTranslate.X = _frame % 2 == 0 ? -1 : 1;
                CatTranslate.Y = -1;
                break;
            case PetAction.Wave:
            case PetAction.SaveSuccess:
                ApplyPoseWithTransition(PetPose.Wave);
                CatTranslate.X = _frame % 4 < 2 ? 0 : 1;
                CatTranslate.Y = -2;
                break;
            case PetAction.Lick:
                ShowSequence(GroomFrames, 205);
                break;
            case PetAction.Roll:
                ShowSequence(RollFrames, 220);
                break;
            case PetAction.LieDown:
                ShowSequence(RestFrames, 380);
                break;
            case PetAction.Sit:
            case PetAction.Yawn:
                ApplyPoseWithTransition(PetPose.Sit);
                CatTranslate.X = 0;
                CatTranslate.Y = _frame % 10 < 5 ? 0 : -1;
                break;
            case PetAction.Typing:
                ApplyPoseWithTransition(_frame % 4 < 2 ? PetPose.Sit : PetPose.Wave);
                CatTranslate.X = _frame % 2 == 0 ? -1 : 1;
                CatTranslate.Y = -1;
                ShowBubble(_strings.PetBubbleTyping, 2);
                break;
            case PetAction.Stretch:
                ApplyPoseWithTransition(PetPose.Stretch);
                CatTranslate.X = 0;
                CatTranslate.Y = _frame % 6 < 3 ? 1 : 0;
                GroundShadow.Opacity = 0.1;
                break;
            case PetAction.Sleep:
                ShowSequence(SleepFrames, 410);
                ShowBubble("Z", 2);
                break;
            case PetAction.LockIntro:
            case PetAction.LockFeedback:
                ApplyPoseWithTransition(_frame % 4 < 2 ? PetPose.Guard : PetPose.Wave);
                CatTranslate.X = 0;
                CatTranslate.Y = -3;
                ShowSparkles(2);
                break;
            case PetAction.Guard:
                ApplyPoseWithTransition(PetPose.Guard);
                CatTranslate.X = _frame % 32 < 16 ? -1 : 1;
                CatTranslate.Y = 0;
                if (!_appearance.Quiet)
                {
                    ShowBubble(_strings.PetBubbleGuard, 2);
                }
                break;
            case PetAction.UnlockWake:
                ApplyPoseWithTransition(_frame % 6 < 3 ? PetPose.Sit : PetPose.Stretch);
                CatTranslate.X = 0;
                CatTranslate.Y = -2;
                ShowSparkles(2);
                break;
            case PetAction.Dragging:
                ApplyPoseWithTransition(PetPose.Guard);
                CatTranslate.X = _frame % 2 == 0 ? -1 : 1;
                CatTranslate.Y = -8;
                CatScale.ScaleY = 1.02;
                GroundShadow.Opacity = 0.06;
                break;
            case PetAction.Land:
                ApplyPoseWithTransition(PetPose.Idle);
                CatTranslate.X = 0;
                CatTranslate.Y = _frame % 4 < 2 ? 3 : -1;
                CatScale.ScaleY = _frame % 4 < 2 ? 0.95 : 1.02;
                break;
        }
    }

    private void StartGuard()
    {
        StartAction(PetAction.Guard, PetPriority.System, TimeSpan.FromDays(1), _strings.PetBubbleGuard, "LOCK");
    }

    private void CompleteAction()
    {
        if (_currentAction == PetAction.LockIntro)
        {
            _appState.Lock();
            if (_appState.CurrentState != LockState.Locked)
            {
                ReturnToIdle();
            }
            return;
        }

        if (_currentAction == PetAction.LockFeedback && _appState.CurrentState == LockState.Locked)
        {
            StartGuard();
            return;
        }

        if (_currentAction == PetAction.UnlockWake || _currentAction == PetAction.Land)
        {
            ShowSparkles(6);
        }

        ReturnToIdle();
    }

    private void ReturnToIdle()
    {
        _currentAction = PetAction.Idle;
        _currentPriority = PetPriority.Idle;
        _actionEndsAt = DateTime.MinValue;
        ApplyPose(PetPose.Idle);
        CatTranslate.X = 0;
        CatTranslate.Y = 0;
        CatScale.ScaleX = 1;
        CatScale.ScaleY = 1;
        GroundShadow.Opacity = 0.14;
    }

    private void StartAction(
        PetAction action,
        PetPriority priority,
        TimeSpan duration,
        string bubble,
        string effect,
        bool force = false)
    {
        if (!force && _currentPriority > priority && _currentAction != PetAction.Idle)
        {
            return;
        }

        _currentAction = action;
        _currentPriority = priority;
        _actionStartedAt = DateTime.UtcNow;
        _actionEndsAt = DateTime.UtcNow + duration;
        if (!_appearance.Quiet && !string.IsNullOrWhiteSpace(bubble))
        {
            ShowBubble(bubble, Math.Max(3, (int)(duration.TotalMilliseconds / FrameMilliseconds)));
        }

        if (!string.IsNullOrWhiteSpace(effect))
        {
            ShowEffect(effect, Math.Max(3, (int)(duration.TotalMilliseconds / FrameMilliseconds)));
        }
    }

    private void ForceAction(
        PetAction action,
        PetPriority priority,
        TimeSpan duration,
        string bubble,
        string effect)
    {
        StartAction(action, priority, duration, bubble, effect, force: true);
    }

    private void RequestTripleClickLock()
    {
        bool shouldLock = _tripleClickLockRequested?.Invoke() ?? true;
        if (shouldLock)
        {
            RequestLock();
            return;
        }

        StartAction(PetAction.EarWiggle, PetPriority.User, TimeSpan.FromMilliseconds(700), _strings.PetBubbleCurious, "?");
    }

    public void CancelPendingLock()
    {
        if (_currentAction == PetAction.LockIntro)
        {
            SpeechBubble.Visibility = Visibility.Collapsed;
            EffectText.Opacity = 0;
            ReturnToIdle();
        }
    }

    private void RequestLock()
    {
        if (_appState.CurrentState == LockState.Locked)
        {
            return;
        }

        if (_isAnimationPaused || !_appState.Ready)
        {
            _appState.Lock();
            return;
        }

        StartAction(PetAction.LockIntro, PetPriority.System, TimeSpan.FromMilliseconds(850), _strings.PetBubbleGuard, "LOCK");
    }

    private void PlayClickResponse()
    {
        MarkUserActivity();
        int choice = _random.Next(4);
        if (choice == 0)
        {
            StartAction(PetAction.Wave, PetPriority.User, TimeSpan.FromMilliseconds(1000), _strings.PetBubbleMeow, "!");
        }
        else if (choice == 1)
        {
            StartAction(PetAction.EarWiggle, PetPriority.User, TimeSpan.FromMilliseconds(700), _strings.PetBubbleCurious, "?");
        }
        else if (choice == 2)
        {
            StartAction(PetAction.Sit, PetPriority.User, TimeSpan.FromMilliseconds(900), string.Empty, "❤");
        }
        else
        {
            StartAction(PetAction.LookRight, PetPriority.User, TimeSpan.FromMilliseconds(800), _strings.PetBubbleHere, "*");
        }
    }

    private void MaybeStartRandomAction()
    {
        DateTime now = DateTime.UtcNow;
        if (now < _nextRandomActionAt)
        {
            return;
        }

        TimeSpan idleFor = now - _lastUserActivity;
        PetAction action;
        TimeSpan duration;
        string bubble = string.Empty;
        string effect = string.Empty;

        if (idleFor.TotalMinutes >= 8 && IsOffCooldown(PetAction.Sleep, TimeSpan.FromMinutes(4)))
        {
            action = PetAction.Sleep;
            duration = TimeSpan.FromSeconds(10);
            bubble = "Z";
        }
        else if (idleFor.TotalMinutes >= 3 && Roll(40) && IsOffCooldown(PetAction.Yawn, TimeSpan.FromSeconds(70)))
        {
            action = PetAction.Yawn;
            duration = TimeSpan.FromSeconds(3);
            bubble = _strings.PetBubbleYawn;
        }
        else if (idleFor.TotalMinutes >= 1 && Roll(35) && IsOffCooldown(PetAction.Stretch, TimeSpan.FromSeconds(80)))
        {
            action = PetAction.Stretch;
            duration = TimeSpan.FromSeconds(4);
            effect = "*";
        }
        else
        {
            int weighted = _random.Next(100);
            if (weighted < 30 && IsOffCooldown(PetAction.EarWiggle, TimeSpan.FromSeconds(8)))
            {
                action = PetAction.EarWiggle;
                duration = TimeSpan.FromMilliseconds(650);
            }
            else if (weighted < 50 && IsOffCooldown(PetAction.LookLeft, TimeSpan.FromSeconds(5)))
            {
                action = Roll(50) ? PetAction.LookLeft : PetAction.LookRight;
                duration = TimeSpan.FromMilliseconds(900);
            }
            else if (weighted < 65 && IsOffCooldown(PetAction.Lick, TimeSpan.FromSeconds(25)))
            {
                action = PetAction.Lick;
                duration = TimeSpan.FromSeconds(2);
            }
            else if (weighted < 72 && IsOffCooldown(PetAction.Roll, TimeSpan.FromMinutes(2)))
            {
                action = PetAction.Roll;
                duration = TimeSpan.FromMilliseconds(1500);
            }
            else if (weighted < 80 && IsOffCooldown(PetAction.LieDown, TimeSpan.FromSeconds(45)))
            {
                action = PetAction.LieDown;
                duration = TimeSpan.FromSeconds(5);
            }
            else if (weighted < 90 && IsOffCooldown(PetAction.Wave, TimeSpan.FromSeconds(45)))
            {
                action = PetAction.Wave;
                duration = TimeSpan.FromMilliseconds(1100);
                effect = "*";
            }
            else
            {
                action = PetAction.Sit;
                duration = TimeSpan.FromSeconds(2);
            }
        }

        SetCooldown(action);
        StartAction(action, PetPriority.Random, duration, bubble, effect);
        _nextRandomActionAt = now.AddSeconds(_random.Next(5, idleFor.TotalSeconds > 60 ? 18 : 11));
    }

    private void UpdateMouseProximity()
    {
        var cursor = Forms.Control.MousePosition;
        WpfPoint mouse = PointFromScreen(new WpfPoint(cursor.X, cursor.Y));
        WpfPoint center = new(Width / 2, Height / 2);
        double dx = mouse.X - center.X;
        double dy = mouse.Y - center.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);

        if (distance > 150)
        {
            return;
        }

        CatTranslate.X = dx switch
        {
            < -80 => -2,
            > 80 => 2,
            _ => 0
        };

        if (distance < 80)
        {
            CatTranslate.Y = -2;
        }

        if (distance < 24 && DateTime.UtcNow >= _nextHoverHeartAt)
        {
            _nextHoverHeartAt = DateTime.UtcNow.AddSeconds(4);
            ShowEffect("❤", 6);
        }
    }

    private bool IsOffCooldown(PetAction action, TimeSpan cooldown)
    {
        return !_cooldowns.TryGetValue(action, out DateTime lastTime)
            || DateTime.UtcNow - lastTime >= cooldown;
    }

    private void SetCooldown(PetAction action)
    {
        _cooldowns[action] = DateTime.UtcNow;
    }

    private bool Roll(int percent)
    {
        return _random.Next(100) < percent;
    }

    private void ShowBubble(string text, int frames)
    {
        if (_appearance.Quiet && _appState.CurrentState == LockState.Normal) return;
        MoodText.Text = text;
        SpeechBubble.Visibility = Visibility.Visible;
        SpeechBubble.Opacity = 0.96;
        _bubbleEndsAt = DateTime.UtcNow.AddMilliseconds(frames * FrameMilliseconds);
    }

    private void ShowEffect(string text, int frames)
    {
        if (_appearance.Quiet && _appState.CurrentState == LockState.Normal)
        {
            return;
        }
        EffectText.Text = text;
        EffectText.Opacity = 1;
        _effectEndsAt = DateTime.UtcNow.AddMilliseconds(frames * FrameMilliseconds);
        ShowSparkles(frames);
    }

    private void ShowSparkles(int frames)
    {
        double opacity = frames > 0 ? 0.9 : 0;
        SparkA.Opacity = opacity;
        SparkB.Opacity = opacity * 0.72;
        SparkC.Opacity = opacity * 0.62;
        _effectEndsAt = DateTime.UtcNow.AddMilliseconds(Math.Max(frames, 1) * FrameMilliseconds);
    }

    private void UpdateTimedChrome()
    {
        DateTime now = DateTime.UtcNow;
        if (SpeechBubble.Visibility == Visibility.Visible && now >= _bubbleEndsAt)
        {
            SpeechBubble.Opacity = 0;
            SpeechBubble.Visibility = Visibility.Collapsed;
        }

        if ((EffectText.Opacity > 0 || SparkA.Opacity > 0) && now >= _effectEndsAt)
        {
            EffectText.Opacity = 0;
            SparkA.Opacity = 0;
            SparkB.Opacity = 0;
            SparkC.Opacity = 0;
        }
    }

    private void ApplyPose(PetPose pose)
    {
        if (_currentPose == pose && CatSprite.Source is not null)
        {
            return;
        }

        _currentPose = pose;
        CatSprite.Source = _sprites[pose];
    }

    private void ApplyPoseWithTransition(PetPose pose)
    {
        if (_currentPose != pose
            && DateTime.UtcNow - _actionStartedAt < TimeSpan.FromMilliseconds(PoseTransitionMilliseconds))
        {
            CatScale.ScaleX = 1.03;
            CatScale.ScaleY = 0.94;
            CatTranslate.Y += 3;
            return;
        }

        ApplyPose(pose);
    }

    private static readonly PetPose[] GroomFrames = [PetPose.Seated, PetPose.Paw, PetPose.Licking, PetPose.Paw,
        PetPose.Licking, PetPose.Paw, PetPose.Licking, PetPose.Paw, PetPose.Seated];
    private static readonly PetPose[] RollFrames = [PetPose.Side, PetPose.Turn, PetPose.Belly,
        PetPose.TurnBack, PetPose.OtherSide, PetPose.Rise];
    private static readonly PetPose[] RestFrames = [PetPose.Crouch, PetPose.Drowsy, PetPose.Crouch];
    private static readonly PetPose[] SleepFrames = [PetPose.Crouch, PetPose.Drowsy, PetPose.Asleep];

    private void ShowSequence(PetPose[] frames, int frameTime)
    {
        int step = (int)((DateTime.UtcNow - _actionStartedAt).TotalMilliseconds / frameTime);
        ApplyPose(frames[Math.Clamp(step, 0, frames.Length - 1)]);
        CatTranslate.X = 0;
        CatTranslate.Y = 0;
    }

    private Dictionary<PetPose, ImageSource> LoadSprites(string skin)
    {
        ImageSource LoadSprite(string name) => Controls.PixelArtwork.ApplyCoat(ReadSprite(name), skin);
        var sprites = new Dictionary<PetPose, ImageSource>
        {
            [PetPose.Idle] = LoadSprite("cat-idle.png"),
            [PetPose.Sit] = LoadSprite("cat-sit.png"),
            [PetPose.Wave] = LoadSprite("cat-wave.png"),
            [PetPose.Stretch] = LoadSprite("cat-stretch.png"),
            [PetPose.Guard] = LoadSprite("cat-guard.png")
        };
        // Keep the paw baseline fixed even though the drawings shift within the sheet.
        AddFrames("cat-rest.png", PetPose.Crouch, [(53,58), (555,60), (1049,70), (58,568), (554,568), (1056,568)]);
        AddFrames("cat-roll.png", PetPose.Side, [(51,44), (559,44), (1056,44), (62,534), (548,534), (1045,534)]);
        return sprites;

        void AddFrames(string fileName, PetPose first, (int X, int Y)[] origins)
        {
            var sheet = ReadSprite(fileName);
            for (int i = 0; i < origins.Length; i++)
            {
                var (x, y) = origins[i];
                var crop = new CroppedBitmap(sheet, new Int32Rect(x, y, 416, 390));
                var frame = new TransformedBitmap(crop, new ScaleTransform(0.35, 0.35));
                frame.Freeze();
                sprites[first + i] = Controls.PixelArtwork.ApplyCoat(frame, skin);
            }
        }
    }


    private static BitmapImage ReadSprite(string fileName)
    {
        BitmapImage image = new();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri($"pack://application:,,,/LockCat;component/Assets/Cat/Sprites/{fileName}", UriKind.Absolute);
        image.EndInit();
        image.Freeze();
        return image;
    }

    private void RootLayer_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        MarkUserActivity();
        if (_appState.CurrentState == LockState.Locked)
        {
            _singleClickTimer.Stop();
            _appState.Unlock();
            e.Handled = true;
            return;
        }

        if (e.ClickCount >= 3)
        {
            _singleClickTimer.Stop();
            RequestTripleClickLock();
            e.Handled = true;
            return;
        }

        if (e.ClickCount == 2)
        {
            _singleClickTimer.Stop();
            e.Handled = true;
            return;
        }

        _isPointerDown = true;
        _isDragging = false;
        _dragStartInWindow = e.GetPosition(this);
        _dragStartOnScreen = PointToScreen(_dragStartInWindow);
        RootLayer.CaptureMouse();
        e.Handled = true;
    }

    private void RootLayer_MouseMove(object sender, WpfMouseEventArgs e)
    {
        if (!_isPointerDown)
        {
            return;
        }

        WpfPoint currentInWindow = e.GetPosition(this);
        WpfPoint currentOnScreen = PointToScreen(currentInWindow);
        Vector delta = currentOnScreen - _dragStartOnScreen;

        if (!_isDragging && Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y) >= DragThreshold)
        {
            _singleClickTimer.Stop();
            _isDragging = true;
            SetMood(PetMood.Dragging);
        }

        if (_isDragging)
        {
            Left += currentInWindow.X - _dragStartInWindow.X;
            Top += currentInWindow.Y - _dragStartInWindow.Y;
            KeepNearWorkArea();
        }
    }

    private void RootLayer_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isPointerDown)
        {
            return;
        }

        _isPointerDown = false;
        RootLayer.ReleaseMouseCapture();

        if (_isDragging)
        {
            FinishDragging();
            e.Handled = true;
            return;
        }

        if (!_singleClickTimer.IsEnabled)
        {
            _singleClickTimer.Start();
        }

        e.Handled = true;
    }

    private void RootLayer_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        MarkUserActivity();
        PetMenuPopup.IsOpen = true;
        StartAction(PetAction.Wave, PetPriority.User, TimeSpan.FromMilliseconds(600), string.Empty, string.Empty);
        e.Handled = true;
    }

    private void RootLayer_LostMouseCapture(object sender, WpfMouseEventArgs e)
    {
        if (_isPointerDown || _isDragging)
        {
            _isPointerDown = false;
            FinishDragging();
        }
    }

    private void FinishDragging()
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;
        SnapToEdges();
        ReportPosition();
        ForceAction(PetAction.Land, PetPriority.User, TimeSpan.FromMilliseconds(760), string.Empty, "*");
    }

    private void LockMenuItem_Click(object sender, RoutedEventArgs e)
    {
        PetMenuPopup.IsOpen = false;
        if (_appState.CurrentState == LockState.Locked)
        {
            _appState.Unlock();
        }
        else
        {
            RequestLock();
        }
    }

    private void Dress_Click(object sender, RoutedEventArgs e)
    {
        PetMenuPopup.IsOpen = false;
        DressRequested?.Invoke();
    }

    private void SettingsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        PetMenuPopup.IsOpen = false;
        _settingsRequested?.Invoke();
    }

    private void PauseAnimationMenuItem_Click(object sender, RoutedEventArgs e)
    {
        PetMenuPopup.IsOpen = false;
        _isAnimationPaused = !_isAnimationPaused;
        UpdateMenuText();
        if (_isAnimationPaused)
        {
            if (_currentAction == PetAction.LockIntro)
            {
                CompleteAction();
            }
        }
        else if (_appState.CurrentState == LockState.Locked)
        {
            StartGuard();
        }
        else
        {
            ReturnToIdle();
        }
    }

    private void TopmostMenuItem_Click(object sender, RoutedEventArgs e)
    {
        PetMenuPopup.IsOpen = false;
        Topmost = !Topmost;
        TopmostRequested?.Invoke(Topmost);
        UpdateMenuText();
    }

    private void HideMenuItem_Click(object sender, RoutedEventArgs e)
    {
        PetMenuPopup.IsOpen = false;
        if (_hidePetRequested is not null)
        {
            _hidePetRequested();
        }
        else
        {
            Hide();
        }
    }

    private void ExitMenuItem_Click(object sender, RoutedEventArgs e)
    {
        PetMenuPopup.IsOpen = false;
        _exitRequested?.Invoke();
    }

    private void MarkUserActivity()
    {
        _lastUserActivity = DateTime.UtcNow;
        _nextRandomActionAt = DateTime.UtcNow.AddSeconds(_random.Next(4, 9));
    }

    private Rect CurrentWorkArea()
    {
        var transform = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
        var center = transform.Transform(new WpfPoint(Left + Width / 2, Top + Height / 2));
        var point = _isDragging ? Forms.Control.MousePosition : new System.Drawing.Point((int)center.X, (int)center.Y);
        var screen = Forms.Screen.FromPoint(point);
        var bounds = screen.WorkingArea;
        transform.Invert();
        return new Rect(transform.Transform(new WpfPoint(bounds.Left, bounds.Top)),
            transform.Transform(new WpfPoint(bounds.Right, bounds.Bottom)));
    }

    private void KeepNearWorkArea()
    {
        Rect area = CurrentWorkArea();
        Left = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width));
        Top = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height));
    }

    private void SnapToEdges()
    {
        Rect area = CurrentWorkArea();
        const double snap = 26;
        if (Math.Abs(Left - area.Left) < snap)
        {
            Left = area.Left + 4;
        }
        else if (Math.Abs(area.Right - (Left + Width)) < snap)
        {
            Left = area.Right - Width - 4;
        }

        if (Top + Height > area.Bottom - 6)
        {
            Top = area.Bottom - Height - 6;
        }
    }

    private enum PetPose
    {
        Idle,
        Sit,
        Wave,
        Stretch,
        Guard,
        Crouch, Drowsy, Asleep, Seated, Paw, Licking,
        Side, Turn, Belly, TurnBack, OtherSide, Rise
    }

    private enum PetAction
    {
        Idle,
        LookLeft,
        LookRight,
        EarWiggle,
        Lick,
        Roll,
        LieDown,
        Yawn,
        Stretch,
        Sit,
        Sleep,
        Wave,
        Typing,
        SaveSuccess,
        LockIntro,    // Pet request waiting for the intro to finish.
        LockFeedback, // Already locked through another entry point.
        Guard,
        UnlockWake,
        Dragging,
        Land
    }

    private enum PetPriority
    {
        Idle = 0,
        Random = 1,
        Context = 2,
        User = 3,
        System = 4
    }
}
