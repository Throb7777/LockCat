namespace LockPig.Localization;

public sealed record LocalizedStrings
{
    public required string Language { get; init; }
    public required string AppName { get; init; }
    public required string SettingsTitle { get; init; }
    public required string HeroSubtitle { get; init; }
    public required string ShortcutSection { get; init; }
    public required string ShortcutDescription { get; init; }
    public required string LockHotkey { get; init; }
    public required string UnlockHotkey { get; init; }
    public required string LockBehaviorSection { get; init; }
    public required string TurnOffMonitor { get; init; }
    public required string TurnOffMonitorDescription { get; init; }
    public required string Advanced { get; init; }
    public required string CatAppearanceSection { get; init; }
    public required string ShowPet { get; init; }
    public required string AlwaysOnTop { get; init; }
    public required string StartupLanguageSection { get; init; }
    public required string StartWithWindows { get; init; }
    public required string InterfaceLanguage { get; init; }
    public required string Synced { get; init; }
    public required string UnsavedChanges { get; init; }
    public required string Cancel { get; init; }
    public required string SaveChanges { get; init; }
    public required string Saved { get; init; }
    public required string HardwareDdc { get; init; }
    public required string WindowsPowerMessage { get; init; }
    public required string RedetectMonitor { get; init; }
    public required string MonitorDetectTitle { get; init; }
    public required string MonitorUnavailable { get; init; }
    public required string LockHotkeyInvalidTitle { get; init; }
    public required string UnlockHotkeyInvalidTitle { get; init; }
    public required string HotkeyConflictTitle { get; init; }
    public required string HotkeyConflictMessage { get; init; }
    public required string HotkeyEmpty { get; init; }
    public required string HotkeyTooManyKeys { get; init; }
    public required string HotkeyUnknownKey { get; init; }
    public required string HotkeyOnlyOneMainKey { get; init; }
    public required string HotkeyNeedsModifierAndMainKey { get; init; }
    public required string TrayLock { get; init; }
    public required string TrayUnlock { get; init; }
    public required string TraySettings { get; init; }
    public required string TrayShowPet { get; init; }
    public required string TrayHidePet { get; init; }
    public required string TrayExit { get; init; }
    public required string TrayLockedSuffix { get; init; }
    public required string PetMenuLockNow { get; init; }
    public required string PetMenuOpenSettings { get; init; }
    public required string PetMenuPauseAnimation { get; init; }
    public required string PetMenuResumeAnimation { get; init; }
    public required string PetMenuAlwaysOnTop { get; init; }
    public required string PetMenuAlwaysOnTopChecked { get; init; }
    public required string PetMenuHidePet { get; init; }
    public required string PetMenuExit { get; init; }
    public required string PetBubbleGuard { get; init; }
    public required string PetBubbleRecovered { get; init; }
    public required string PetBubbleDragging { get; init; }
    public required string PetBubbleSettings { get; init; }
    public required string PetBubbleSaved { get; init; }
    public required string PetBubbleTyping { get; init; }
    public required string PetBubbleMeow { get; init; }
    public required string PetBubbleCurious { get; init; }
    public required string PetBubbleHere { get; init; }
    public required string PetBubbleYawn { get; init; }
    public required string PetTripleClickPromptTitle { get; init; }
    public required string PetTripleClickPromptRemaining { get; init; }
    public required string PetTripleClickPromptLock { get; init; }
    public required string KeyboardOnly { get; init; }
    public required string LockAndOff { get; init; }
    public required string DisplayOnly { get; init; }
    public required string HotkeyBusy { get; init; }
    public required string NotReady { get; init; }
    public required string SaveFailed { get; init; }
    public required string LockedEdit { get; init; }
    public required string Dress { get; init; }
    public required string Done { get; init; }
    public required string Defaults { get; init; }
    public required string Small { get; init; }
    public required string Medium { get; init; }
    public required string Large { get; init; }
    public required string PowerTitle { get; init; }
    public required string MonitorTitle { get; init; }
    public required string Supported { get; init; }
    public required string Fallback { get; init; }
    public required string AllWindows { get; init; }
    public required string AllHardware { get; init; }
    public required string QuickMenu { get; init; }
    public required string TestKey { get; init; }
    public required string TestHelp { get; init; }
    public required string TestOk { get; init; }
    public required string TestFailed { get; init; }
    public required string RecoveryHint { get; init; }
    public required string PetHint { get; init; }
    public required string PetSizeLabel { get; init; }
    public required string OpacityLabel { get; init; }
    public required string Skin { get; init; }
    public required string Orange { get; init; }
    public required string Black { get; init; }
    public required string Tuxedo { get; init; }
    public required string Quiet { get; init; }
    public required string FindPet { get; init; }
    public required string PowerHelp { get; init; }
    public required string LastCommand { get; init; }
    public required string Displays { get; init; }
    public required string Detecting { get; init; }
    public required string Theme { get; init; }
    public required string Follow { get; init; }
    public required string Light { get; init; }
    public required string Dark { get; init; }
    public required string PetTripleClickPromptSkip { get; init; }
}

public static class Strings
{
    public const string AppName = "LockCat";

    public static LocalizedStrings For(string? language)
    {
        return NormalizeLanguage(language) switch
        {
            "en-US" => English,
            "ja-JP" => Japanese,
            _ => Chinese
        };
    }

    public static string NormalizeLanguage(string? language)
    {
        return language switch
        {
            "en-US" => "en-US",
            "ja-JP" => "ja-JP",
            _ => "zh-CN"
        };
    }

    private static readonly LocalizedStrings Chinese = new()
    {
        Language = "zh-CN",
        AppName = AppName,
        SettingsTitle = "LockCat 设置",
        HeroSubtitle = "让小猫帮你暂时锁住键盘和屏幕",
        ShortcutSection = "快捷键",
        ShortcutDescription = "点击键帽可重新设置组合键。",
        LockHotkey = "锁定快捷键",
        UnlockHotkey = "恢复快捷键",
        LockBehaviorSection = "锁定行为",
        PowerHelp = "优先使用 DDC/CI，不支持时改用 Windows。",
        TurnOffMonitor = "锁定时关闭屏幕",
        TurnOffMonitorDescription = "关闭显示器，电脑仍正常运行。",
        Advanced = "高级",
        CatAppearanceSection = "小猫外观",
        ShowPet = "显示桌面小猫",
        AlwaysOnTop = "小猫保持置顶",
        StartupLanguageSection = "启动与个性化",
        StartWithWindows = "开机自启动",
        InterfaceLanguage = "界面语言",
        Synced = "设置已同步",
        UnsavedChanges = "有未保存的更改",
        Cancel = "取消",
        SaveChanges = "保存更改",
        Saved = "已保存",
        HardwareDdc = "自动选择（推荐）",
        WindowsPowerMessage = "Windows 兼容关屏",
        RedetectMonitor = "重新检测",
        MonitorDetectTitle = "显示器检测",
        MonitorUnavailable = "当前显示器未报告 DDC/CI 电源控制能力。",
        LockHotkeyInvalidTitle = "锁定快捷键无效",
        UnlockHotkeyInvalidTitle = "恢复快捷键无效",
        HotkeyConflictTitle = "快捷键冲突",
        HotkeyConflictMessage = "锁定快捷键和恢复快捷键不能相同。",
        HotkeyEmpty = "快捷键不能为空。",
        HotkeyTooManyKeys = "快捷键最多只能包含三个键。",
        HotkeyUnknownKey = "无法识别按键：{0}",
        HotkeyOnlyOneMainKey = "快捷键只能有一个主键。",
        HotkeyNeedsModifierAndMainKey = "快捷键需要至少一个修饰键和一个主键。",
        TrayLock = "锁定",
        TrayUnlock = "恢复",
        TraySettings = "设置",
        TrayShowPet = "显示小猫",
        TrayHidePet = "隐藏小猫",
        TrayExit = "退出",
        TrayLockedSuffix = "已锁定",
        PetMenuLockNow = "立即锁定",
        PetMenuOpenSettings = "打开设置",
        PetMenuPauseAnimation = "暂停动画",
        PetMenuResumeAnimation = "继续动画",
        PetMenuAlwaysOnTop = "小猫置顶",
        PetMenuAlwaysOnTopChecked = "小猫置顶 ✓",
        PetMenuHidePet = "隐藏小猫",
        PetMenuExit = "退出 LockCat",
        PetBubbleGuard = "值班",
        PetBubbleRecovered = "回来了",
        PetBubbleDragging = "拎起",
        PetBubbleSettings = "设置",
        PetBubbleSaved = "已保存",
        PetBubbleTyping = "敲键",
        PetBubbleMeow = "喵",
        PetBubbleCurious = "嗯？",
        PetBubbleHere = "在呢",
        PetBubbleYawn = "哈欠",
        PetTripleClickPromptTitle = "三连击锁定",
        PetTripleClickPromptRemaining = "这类提示还会出现 {0} 次。",
        PetTripleClickPromptLock = "这次锁定",
        KeyboardOnly = "仅锁键盘",
        LockAndOff = "锁定并关屏",
        DisplayOnly = "仅关闭屏幕",
        HotkeyBusy = "无法注册快捷键 {0}，请更换组合或释放占用后重试。",
        NotReady = "锁定不可用，请检查快捷键或重启 LockCat。",
        SaveFailed = "保存失败，请检查权限后重试。",
        LockedEdit = "请先恢复键盘，再更改设置。",
        Dress = "装扮小猫",
        Done = "完成",
        Defaults = "恢复默认",
        Small = "小",
        Medium = "标准",
        Large = "大",
        PowerTitle = "关屏方式",
        MonitorTitle = "显示器设置",
        Supported = "支持 DDC/CI",
        Fallback = "使用 Windows 兼容模式",
        AllWindows = "当前将通过 Windows 统一关屏。",
        AllHardware = "所有显示器均支持 DDC/CI，将优先使用硬件关屏。",
        QuickMenu = "临时操作",
        TestKey = "试按恢复键",
        TestHelp = "请按已保存的恢复键",
        TestOk = "已收到恢复键",
        TestFailed = "未收到恢复键",
        RecoveryHint = "按 {0} 或在托盘选择“恢复”。",
        PetHint = "也可单击小猫恢复。",
        PetSizeLabel = "大小",
        OpacityLabel = "透明度",
        Skin = "毛色",
        Orange = "橘猫",
        Black = "黑猫",
        Tuxedo = "奶牛猫",
        Quiet = "安静模式",
        FindPet = "找回小猫",
        LastCommand = "最近的电源指令",
        Displays = "显示器",
        Detecting = "正在检测…",
        Theme = "界面主题",
        Follow = "跟随系统",
        Light = "浅色",
        Dark = "深色",
        PetTripleClickPromptSkip = "这次不锁"
    };

    private static readonly LocalizedStrings English = Chinese with
    {
        Language = "en-US",
        SettingsTitle = "LockCat Settings",
        HeroSubtitle = "Let your cat temporarily lock the keyboard and screen",
        ShortcutSection = "Shortcuts",
        ShortcutDescription = "Click a keycap to reset the key combo.",
        LockHotkey = "Lock shortcut",
        UnlockHotkey = "Recovery shortcut",
        LockBehaviorSection = "Lock behavior",
        PowerHelp = "Use DDC/CI first, then Windows if needed.",
        TurnOffMonitor = "Turn off screen when locked",
        TurnOffMonitorDescription = "The computer keeps running with the display off.",
        Advanced = "Advanced",
        CatAppearanceSection = "Cat Appearance",
        ShowPet = "Show desktop cat",
        AlwaysOnTop = "Keep cat on top",
        StartupLanguageSection = "Startup & personalization",
        StartWithWindows = "Start with Windows",
        InterfaceLanguage = "Interface language",
        Synced = "Settings synced",
        UnsavedChanges = "Unsaved changes",
        Cancel = "Cancel",
        SaveChanges = "Save Changes",
        Saved = "Saved",
        HardwareDdc = "Automatic (recommended)",
        WindowsPowerMessage = "Windows screen-off",
        RedetectMonitor = "Detect again",
        MonitorDetectTitle = "Monitor Detection",
        MonitorUnavailable = "The current monitor does not report DDC/CI power-control support.",
        LockHotkeyInvalidTitle = "Invalid lock shortcut",
        UnlockHotkeyInvalidTitle = "Invalid recovery shortcut",
        HotkeyConflictTitle = "Shortcut conflict",
        HotkeyConflictMessage = "The lock shortcut and recovery shortcut cannot be the same.",
        HotkeyEmpty = "Shortcut cannot be empty.",
        HotkeyTooManyKeys = "A shortcut can contain at most three keys.",
        HotkeyUnknownKey = "Unrecognized key: {0}",
        HotkeyOnlyOneMainKey = "A shortcut can only have one main key.",
        HotkeyNeedsModifierAndMainKey = "A shortcut needs at least one modifier and one main key.",
        TrayLock = "Lock",
        TrayUnlock = "Recover",
        TraySettings = "Settings",
        TrayShowPet = "Show Cat",
        TrayHidePet = "Hide Cat",
        TrayExit = "Exit",
        TrayLockedSuffix = "Locked",
        PetMenuLockNow = "Lock Now",
        PetMenuOpenSettings = "Open Settings",
        PetMenuPauseAnimation = "Pause Animation",
        PetMenuResumeAnimation = "Resume Animation",
        PetMenuAlwaysOnTop = "Cat On Top",
        PetMenuAlwaysOnTopChecked = "Cat On Top ✓",
        PetMenuHidePet = "Hide Cat",
        PetMenuExit = "Exit LockCat",
        PetBubbleGuard = "Guard",
        PetBubbleRecovered = "Back",
        PetBubbleDragging = "Lifted",
        PetBubbleSettings = "Settings",
        PetBubbleSaved = "Saved",
        PetBubbleTyping = "Typing",
        PetBubbleMeow = "Meow",
        PetBubbleCurious = "Hm?",
        PetBubbleHere = "Here",
        PetBubbleYawn = "Yawn",
        PetTripleClickPromptTitle = "Triple-click lock",
        PetTripleClickPromptRemaining = "This hint will appear {0} more time(s).",
        PetTripleClickPromptLock = "Lock this time",
        KeyboardOnly = "Lock keyboard only",
        LockAndOff = "Lock and turn off display",
        DisplayOnly = "Turn off display only",
        HotkeyBusy = "Cannot register {0}. Choose another shortcut or free it and retry.",
        NotReady = "Locking unavailable. Check your shortcuts or restart LockCat.",
        SaveFailed = "Cannot save. Check permissions and retry.",
        LockedEdit = "Unlock the keyboard before changing settings.",
        Dress = "Customize cat",
        Done = "Done",
        Defaults = "Reset to defaults",
        Small = "Small",
        Medium = "Standard",
        Large = "Large",
        PowerTitle = "Display power",
        MonitorTitle = "Display settings",
        Supported = "DDC/CI supported",
        Fallback = "Windows compatibility mode",
        AllWindows = "Windows will turn off all displays.",
        AllHardware = "All displays support DDC/CI. Hardware controls will be tried first.",
        QuickMenu = "Quick actions",
        TestKey = "Test recovery key",
        TestHelp = "Press the saved shortcut",
        TestOk = "Shortcut received",
        TestFailed = "No shortcut received",
        RecoveryHint = "Press {0} or select Restore in the tray.",
        PetHint = "You can also click the cat.",
        PetSizeLabel = "Size",
        OpacityLabel = "Opacity",
        Skin = "Coat",
        Orange = "Ginger",
        Black = "Black",
        Tuxedo = "Tuxedo",
        Quiet = "Quiet mode",
        FindPet = "Bring cat back",
        LastCommand = "Last power command",
        Displays = "Display",
        Detecting = "Checking…",
        Theme = "Theme",
        Follow = "System",
        Light = "Light",
        Dark = "Dark",
        PetTripleClickPromptSkip = "Not this time"
    };

    private static readonly LocalizedStrings Japanese = Chinese with
    {
        Language = "ja-JP",
        SettingsTitle = "LockCat 設定",
        HeroSubtitle = "猫がキーボードと画面を一時的にロックします",
        ShortcutSection = "ショートカット",
        ShortcutDescription = "キーキャップをクリックして組み合わせを変更できます。",
        LockHotkey = "ロック用ショートカット",
        UnlockHotkey = "復帰用ショートカット",
        LockBehaviorSection = "ロック動作",
        PowerHelp = "DDC/CI 非対応時は Windows で消灯。",
        TurnOffMonitor = "ロック時に画面をオフ",
        TurnOffMonitorDescription = "画面を消しても PC は動作を続けます。",
        Advanced = "詳細",
        CatAppearanceSection = "猫の表示",
        ShowPet = "デスクトップの猫を表示",
        AlwaysOnTop = "猫を最前面に表示",
        StartupLanguageSection = "起動とカスタマイズ",
        StartWithWindows = "Windows 起動時に開始",
        InterfaceLanguage = "表示言語",
        Synced = "設定は同期済み",
        UnsavedChanges = "変更未保存",
        Cancel = "キャンセル",
        SaveChanges = "変更を保存",
        Saved = "保存しました",
        HardwareDdc = "自動選択（推奨）",
        WindowsPowerMessage = "Windows 互換の画面オフ",
        RedetectMonitor = "再検出",
        MonitorDetectTitle = "モニター検出",
        MonitorUnavailable = "現在のモニターは DDC/CI 電源制御に対応していません。",
        LockHotkeyInvalidTitle = "ロック用ショートカットが無効です",
        UnlockHotkeyInvalidTitle = "復帰用ショートカットが無効です",
        HotkeyConflictTitle = "ショートカットの競合",
        HotkeyConflictMessage = "ロック用と復帰用のショートカットは同じにできません。",
        HotkeyEmpty = "ショートカットは空にできません。",
        HotkeyTooManyKeys = "ショートカットは最大 3 キーまでです。",
        HotkeyUnknownKey = "認識できないキー：{0}",
        HotkeyOnlyOneMainKey = "メインキーは 1 つだけ指定できます。",
        HotkeyNeedsModifierAndMainKey = "少なくとも 1 つの修飾キーと 1 つのメインキーが必要です。",
        TrayLock = "ロック",
        TrayUnlock = "復帰",
        TraySettings = "設定",
        TrayShowPet = "猫を表示",
        TrayHidePet = "猫を隠す",
        TrayExit = "終了",
        TrayLockedSuffix = "ロック中",
        PetMenuLockNow = "今すぐロック",
        PetMenuOpenSettings = "設定を開く",
        PetMenuPauseAnimation = "アニメ停止",
        PetMenuResumeAnimation = "アニメ再開",
        PetMenuAlwaysOnTop = "猫を最前面",
        PetMenuAlwaysOnTopChecked = "猫を最前面 ✓",
        PetMenuHidePet = "猫を隠す",
        PetMenuExit = "LockCat を終了",
        PetBubbleGuard = "見張り中",
        PetBubbleRecovered = "おかえり",
        PetBubbleDragging = "持ち上げ",
        PetBubbleSettings = "設定",
        PetBubbleSaved = "保存",
        PetBubbleTyping = "入力中",
        PetBubbleMeow = "にゃ",
        PetBubbleCurious = "え？",
        PetBubbleHere = "いるよ",
        PetBubbleYawn = "あくび",
        PetTripleClickPromptTitle = "3 回クリックでロック",
        PetTripleClickPromptRemaining = "この案内はあと {0} 回表示されます。",
        PetTripleClickPromptLock = "今回はロック",
        KeyboardOnly = "キーボードのみロック",
        LockAndOff = "ロックして画面をオフ",
        DisplayOnly = "画面のみオフ",
        HotkeyBusy = "{0} を登録できません。他のキーを選択するか、競合を解消してください。",
        NotReady = "ロック不可。キーを確認するか再起動してください。",
        SaveFailed = "保存できません。アクセス権を確認してください。",
        LockedEdit = "設定の変更前にロックを解除してください。",
        Dress = "猫の着せ替え",
        Done = "完了",
        Defaults = "初期設定に戻す",
        Small = "小",
        Medium = "標準",
        Large = "大",
        PowerTitle = "画面の電源制御",
        MonitorTitle = "モニター設定",
        Supported = "DDC/CI 対応",
        Fallback = "Windows 互換モード",
        AllWindows = "Windows ですべての画面を消灯します。",
        AllHardware = "すべての画面で DDC/CI を優先します。",
        QuickMenu = "一時操作",
        TestKey = "復帰キーのテスト",
        TestHelp = "登録済みの復帰キーを押してください",
        TestOk = "復帰キーを確認しました",
        TestFailed = "キーを確認できませんでした",
        RecoveryHint = "{0} またはトレイの復帰で解除できます。",
        PetHint = "猫をクリックしても解除できます。",
        PetSizeLabel = "大きさ",
        OpacityLabel = "不透明度",
        Skin = "毛色",
        Orange = "茶トラ",
        Black = "黒猫",
        Tuxedo = "白黒猫",
        Quiet = "静音モード",
        FindPet = "猫を呼び戻す",
        LastCommand = "直近の電源指令",
        Displays = "画面",
        Detecting = "確認中…",
        Theme = "テーマ",
        Follow = "システム",
        Light = "ライト",
        Dark = "ダーク",
        PetTripleClickPromptSkip = "今回はしない"
    };
}
