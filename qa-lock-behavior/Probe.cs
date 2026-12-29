using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LockPig.Models;
using LockPig.Services;
using LockPig.Windows;
using Button = System.Windows.Controls.Button;

namespace LockPig;

sealed class TestApp : App
{
    protected override void OnStartup(StartupEventArgs e) {}
    protected override void OnExit(ExitEventArgs e) {}
}

public partial class App
{
    internal void Bind(PetWindow pet, AppSettings config, SettingsStore store, AppState state)
    {
        _appState = state;
        _petWindow = pet;
        _settings = config;
        _settingsStore = store;
    }
    internal void SavePosition(double x, double y) => SavePetPosition(x,y);
    internal void ThemeFromSettings() => ApplySystemTheme();
    internal void Recover() => OnHotkeyPressed(HotkeyAction.Unlock);
    internal bool Confirm() => ConfirmPetTripleClickLock();
}
static class Probe
{
    static int count;
    static void Expect(bool ok, string test)
    {
        if (!ok) throw new Exception(test);
        Console.WriteLine($"{++count}: PASS {test}");
    }
    static void Wait(int ms)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(ms) };
        timer.Tick += (_,_)=> {timer.Stop();frame.Continue=false;};
        timer.Start();
        Dispatcher.PushFrame(frame);
    }
    static void Render(FrameworkElement element, string name)
    {
        element.UpdateLayout();
        int w=(int)element.ActualWidth, h=(int)element.ActualHeight;
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var c=visual.RenderOpen()) c.DrawRectangle(new VisualBrush(element),null,new Rect(0,0,w,h));
        bmp.Render(visual);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using var file=File.Create(name+".png");
        png.Save(file);
    }
    static void Offscreen(Window w)
    {
        w.WindowStartupLocation=WindowStartupLocation.Manual;
        w.Left=-12000;
        w.Top=-12000;
        w.Topmost=false;
        w.ShowActivated=false;
        w.ShowInTaskbar=false;
    }
    static void Click(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    static void Press(PetWindow w,int n)
    {
        var e=new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left)
            {RoutedEvent=UIElement.MouseLeftButtonDownEvent};
        typeof(MouseButtonEventArgs).GetProperty("ClickCount")!.SetValue(e,n);
        w.RootLayer.RaiseEvent(e);
    }
    [STAThread]
    static int Main()
    {
        var output = Path.Combine(AppContext.BaseDirectory, "results", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(output);
        Directory.SetCurrentDirectory(output);
        Console.WriteLine(output);
        try { Run(); return 0; }
        catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    static void Run()
    {
        var app=new TestApp { ShutdownMode=ShutdownMode.OnExplicitShutdown };
        void Theme(string theme)
        {
            app.Resources.MergedDictionaries.Clear();
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source=new Uri($"pack://application:,,,/LockCat;component/Themes/LockCat.{theme}.xaml") });
        }
        Theme("Light");
        var file=Path.GetFullPath("probe-config.json");
        var store=new SettingsStore(file);
        File.WriteAllText(file,"{broken");
        store.Save(store.Load());
        Expect(Directory.EnumerateFiles(".","probe-config.json.invalid-*").Any(p=>File.ReadAllText(p)=="{broken"),"corrupt config backed up");
        File.WriteAllText(file,"{ \"UnlockHotkey\":null, \"PetOpacity\":4, \"PetTripleClickLockPromptCount\":-5 }");
        var config=store.Load();
        Expect(config.UnlockHotkey==HotkeyGesture.DefaultUnlock && config.PetOpacity==1 && config.PetTripleClickLockPromptCount==0,"legacy settings normalized");
        config.TurnOffMonitorOnLock=false;
        config.PetAlwaysOnTop=false;
        store.Save(config);
        using(var read=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
        {
            try { store.Save(config with { PetSize=125 }); throw new Exception("write accepted"); }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) {}
        }
        Expect(store.Load()==config && !Directory.EnumerateFiles(".","probe-config*.tmp").Any(),"write failure preserves prior settings");
        var keyboard=new KeyboardHookService(()=>config.UnlockHotkey);
        using var hw=new DdcMonitorService();
        var power = new List<int>();
        var monitor=new MonitorService(hw, value => { power.Add(value); return true; });
        using var hotkeys=new HotkeyService();
        AppSettings Pair(Key a,Key b)=>new AppSettings {
            LockHotkey=new(a,ModifierKeys.Alt|ModifierKeys.Control), UnlockHotkey=new(b,ModifierKeys.Alt|ModifierKeys.Control) };
        var one=Pair(Key.F24,Key.F23);
        var two=Pair(Key.F22,Key.F21);
        var state=new AppState(config,keyboard,monitor,hotkeys);
        state.Lock();
        Expect(state.CurrentState==LockState.Normal && !keyboard.Locked,"no lock before registration");
        Expect(hotkeys.Apply(one)==null && hotkeys.Ready,"real Windows hotkey registration");
        Expect(hotkeys.Apply(Pair(Key.F23,Key.F24))==null,"swap bindings without releasing previous pair");
        using(var other=new HotkeyService())
        {
            Expect(other.Apply(two)==null,"register competing pair");
            bool committed=false;
            Expect(hotkeys.Apply(Pair(Key.F22,Key.F20),()=>committed=true)==two.LockHotkey && !committed,"conflict rollback");
            using var third=new HotkeyService();
            Expect(third.Apply(Pair(Key.F20,Key.F19))==null,"staged registration released");
            Expect(third.Apply(one)!=null,"old pair remains owned");
        }
        try { hotkeys.Apply(two,()=>throw new IOException()); }
        catch(IOException) {}
        using(var other=new HotkeyService()) Expect(other.Apply(two)==null && other.Apply(one)!=null,"save failure rolls back hotkeys");
        keyboard.Available=false;
        state.Lock(true);
        Expect(!keyboard.Locked && !state.Ready,"hook unavailable fails open");
        keyboard.Available=true;
        int prompts=0;
        var pet=new PetWindow(state,config,tripleClickLockRequested:app.Confirm);
        app.Bind(pet,config,store,state);
        config.Theme="dark";
        app.ThemeFromSettings();
        Expect(app.Resources.MergedDictionaries.Any(d=>d.Source.OriginalString.Contains("Dark")),"saved dark theme loads");
        config.Theme="light";
        app.ThemeFromSettings();
        state.StateChanged+=s=>pet.SetMood(s==LockState.Locked?PetMood.Locked:PetMood.Recovered);
        Offscreen(pet);
        pet.Loaded+=(_,_)=>Offscreen(pet);
        pet.Show();
        Wait(200);
        EventManager.RegisterClassHandler(typeof(PetLockPromptWindow),FrameworkElement.LoadedEvent,new RoutedEventHandler((s,e)=>{
            var dialog=(PetLockPromptWindow)s;
            Offscreen(dialog);
            prompts++;
            dialog.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
                Render(dialog,"prompt");
                Click(prompts==1?dialog.SkipButton:dialog.LockButton);
            }));
        }));
        var menu=(Button)((FrameworkElement)pet.PetMenuLockText.Parent).Parent;
        Click(pet.PauseAnimationButton);
        Press(pet,3);
        Expect(!keyboard.Locked && prompts==1,"pause + cancel");
        Press(pet,3);
        Expect(keyboard.Locked && prompts==2 && store.Load().PetTripleClickLockPromptCount==2,"pause + accept + persisted prompt count");
        Press(pet,1);
        Expect(!keyboard.Locked,"single click recovery");
        Press(pet,3);
        Expect(keyboard.Locked && prompts==2,"third triple bypasses prompt");
        Click(menu);
        Expect(!keyboard.Locked,"menu unlock");
        Click(menu);
        Expect(keyboard.Locked,"paused menu lock");
        Click(pet.PauseAnimationButton);
        Press(pet,1);
        Click(menu);
        Wait(180);
        Expect(!keyboard.Locked,"intro still plays");
        Click(pet.PauseAnimationButton);
        Expect(keyboard.Locked,"pause during intro");
        state.Unlock();
        state.Lock(false);
        pet.Hide();
        Wait(1500);
        Expect(keyboard.Locked,"hidden and paused pet keeps keyboard locked");
        app.Recover();
        Expect(!keyboard.Locked,"explicit recovery while pet is hidden");
        state.Lock(false);
        Expect(keyboard.Locked,"manual relock");
        state.Unlock();
        Expect(power.Count==0,"no power commands for keyboard only");
        pet.Show();
        Click(pet.PauseAnimationButton);
        Click(menu);
        app.Recover();
        Wait(1100);
        Expect(!keyboard.Locked,"recover cancels pending lock during intro");
        Click(menu);
        Wait(1100);
        Expect(keyboard.Locked,"normal animated lock");
        state.Unlock();
        config.PetSize=125;
        config.PetSkin="tuxedo";
        config.QuietMode=true;
        pet.ApplySettings(config);
        Expect(pet.Width==225,"larger coat applied");
        bool top=false;
        pet.TopmostRequested+=value=>top=value;
        Click(pet.TopmostButton);
        Expect(top,"topmost callback");
        Click(pet.TopmostButton);
        var poses = (System.Collections.IDictionary)typeof(PetWindow).GetField("_sprites",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(pet)!;
        int frames = 0;
        foreach (System.Collections.DictionaryEntry entry in poses)
        {
            if ((int)entry.Key < 5) continue;
            var sprite = (BitmapSource)entry.Value!;
            Expect(sprite.PixelWidth > 130 && sprite.PixelHeight > 120, $"frame {entry.Key}");
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(sprite));
            using var fileStream = File.Create($"sprite-{frames++}.png");
            png.Save(fileStream);
        }
        Expect(frames==12,"12 new animation frames");
        var menuHost=new Window { SizeToContent=SizeToContent.WidthAndHeight, WindowStyle=WindowStyle.None };
        Offscreen(menuHost);
        var menuView=(FrameworkElement)pet.PetMenuPopup.Child;
        pet.PetMenuPopup.Child=null;
        menuHost.Content=menuView;
        menuHost.Show();
        Wait(120);
        Render(menuView,"menu");
        menuHost.Close();
        bool dressRequested=false;
        pet.DressRequested+=()=>dressRequested=true;
        Click(pet.DressButton);
        Expect(dressRequested,"dress menu callback");
        state.Lock(false);
        Expect(!pet.DressButton.IsVisible && pet.PetMenuLockText.Text.Contains(config.UnlockHotkey.ToString()),"locked recovery menu");
        state.Unlock();
        pet.Close();
        AppSettings? saved=null;
        bool allowSave=false;
        config.PetAlwaysOnTop=true;
        config.PetSkin="orange";
        config.TurnOffMonitorOnLock=true;
        config.Theme="system";
        var desktop = new PetWindow(state,config) { ShowActivated=false, IsHitTestVisible=false };
        desktop.RootLayer.Opacity=0; // Exercise a real window without displaying a test pet.
        desktop.Show();
        Wait(60);
        desktop.Left=SystemParameters.WorkArea.Left+180;
        desktop.Top=SystemParameters.WorkArea.Top+150;
        desktop.PositionChanged+=app.SavePosition;
        app.Bind(desktop,config,store,state);
        store.Save(config);
        PetAppearance preview=PetAppearance.From(config);
        var win=new SettingsWindow(config,new StartupService(),monitor,state,s=>
        {
            saved=s;
            if (!allowSave) return false;
            store.Save(s);
            desktop.ApplySettings(s);
            app.Bind(desktop,s,store,state);
            return true;
        }, v=>{preview=v;desktop.PreviewAppearance(v);});
        win.Width=1160;
        win.Height=920;
        Offscreen(win);
        win.Show();
        Wait(360);
        Render(win,"keys");
        Expect(!win.SaveButton.IsEnabled,"initial form unchanged");
        Click(win.TestButton);
        Expect(win.HandleShortcut(HotkeyAction.Lock,config) && !keyboard.Locked,"trial absorbs lock shortcut");
        Expect(win.HandleShortcut(HotkeyAction.Unlock,config) && !win.HandleShortcut(HotkeyAction.Lock,config),"trial completes once");
        win.TurnOffMonitorSwitch.IsChecked=false;
        Click(win.SaveButton);
        Expect(win.SaveButton.IsEnabled && saved?.TurnOffMonitorOnLock==false,"failed save stays editable");
        allowSave=true;
        Click(win.SaveButton);
        Expect(!win.SaveButton.IsEnabled && saved?.PetSize==125,"successful save clears dirty state");
        void Open(bool dress, Action<OptionsWindow> check, bool accept)
        {
            Exception? error = null;
            win.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
                var dialog=win.OwnedWindows.OfType<OptionsWindow>().Single();
                try
                {
                    Wait(95);
                    check(dialog);
                    if (accept) Click(dialog.DoneButton);
                    else Click(dialog.CloseButton);
                }
                catch (Exception ex)
                {
                    error = ex;
                    dialog.Close();
                }
            }));
            Click(dress ? win.DressButton : win.MonitorModeAnchor);
            if (error != null) throw error;
        }
        win.ShowPetSwitch.IsChecked=false;
        win.AlwaysOnTopSwitch.IsChecked=false;
        Expect(!desktop.IsVisible && !desktop.Topmost && store.Load().PetVisible,"visibility and topmost preview only");
        Open(true,d=>Expect(desktop.IsVisible && desktop.Topmost,"hidden cat exposed for dress"),false);
        Expect(!desktop.IsVisible && !desktop.Topmost,"hidden cat restored on dialog cancel");
        Open(true,d=>d.PetOpacitySlider.Value=64,true);
        Expect(!desktop.IsVisible && !desktop.Topmost && desktop.Opacity==0.64,"hidden cat restored on Done");
        Click(win.CancelButton);
        Expect(desktop.IsVisible && desktop.Topmost && desktop.Opacity==1,"cancel restores desktop");
        win.ShowPetSwitch.IsChecked=false;
        win.ShowPetSwitch.IsChecked=true;
        Expect(!win.SaveButton.IsEnabled,"reverted switch clears dirty flag");
        var original=store.Load();
        Click(desktop.PauseAnimationButton);
        var oldPose=desktop.CatSprite.Source;
        var oldX=desktop.Left;
        var oldY=desktop.Top;
        Open(true,d=>
        {
            d.Black.IsChecked=true;
            d.Small.IsChecked=true;
            d.PetOpacitySlider.Value=43;
            Expect(desktop.CatSprite.Source!=oldPose && desktop.Width==135 && desktop.Opacity==0.43,"desktop changes before Done");
            Expect(Math.Abs(desktop.Left+67.5-oldX-112.5)<1.1 && Math.Abs(desktop.Top+124.5-oldY-207.5)<1.1,"feet stay anchored");
            var sprite=desktop.CatSprite.Source;
            for(int i=20;i<=100;i++) d.PetOpacitySlider.Value=i;
            Expect(desktop.CatSprite.Source==sprite && desktop.Opacity==1,"slider reuses paused sprite");
            d.QuietSwitch.IsChecked=false;
            desktop.NotifySettingsOpened();
            Expect(desktop.SpeechBubble.IsVisible,"unmuted feedback");
            d.QuietSwitch.IsChecked=true;
            Expect(!desktop.SpeechBubble.IsVisible && preview.Quiet,"quiet immediately hides bubble");
            Expect(store.Load()==original,"no disk change during preview");
        },false);
        Expect(desktop.CatSprite.Source==oldPose && Math.Abs(desktop.Left-oldX)<1.1 && Math.Abs(desktop.Top-oldY)<1.1,
            "cancel restores original coat and position");
        Open(true,d=>d.PetOpacitySlider.Value=67,true);
        Open(true,d=>d.PetOpacitySlider.Value=49,false);
        Expect(desktop.Opacity==0.67 && win.SaveButton.IsEnabled,"nested cancel restores earlier draft");
        Open(true,d=>d.PetOpacitySlider.Value=100,true);
        Expect(!win.SaveButton.IsEnabled,"reverted appearance clears dirty flag");
        Open(true,d=>d.Tuxedo.IsChecked=true,true);
        allowSave=false;
        Click(win.SaveButton);
        Expect(win.SaveButton.IsEnabled && preview.Skin=="tuxedo" && store.Load()==original,"save failure keeps editable preview");
        allowSave=true;
        desktop.ResetPosition();
        Expect(store.Load().PetLeft!=null && store.Load().PetSkin=="orange","position save excludes preview");
        Click(win.CancelButton);
        Click(desktop.PauseAnimationButton);
        Open(true, d =>
        {
            Click(d.ResetButton);
            Expect(d.Orange.IsChecked==true && d.Medium.IsChecked==true && !d.QuietSwitch.IsChecked,"reset coat and quiet mode");
            d.PetOpacitySlider.Value=90;
            Wait(300);
            Render(d,"dress");
            double normalHeight=d.PetPreview.Height;
            d.Black.IsChecked=true;
            d.Small.IsChecked=true;
            d.PetOpacitySlider.Value=55;
            Expect(Math.Abs(d.PetPreview.Height/normalHeight-0.75)<0.01 && d.PetPreview.Opacity==0.55,"live preview");
        },true);
        Expect(Math.Abs(preview.Opacity-0.55)<0.001 && win.SaveButton.IsEnabled,"draft applied");
        Click(win.SaveButton);
        Expect(saved?.PetSkin=="black" && saved.PetSize==75 && saved.PetOpacity==0.55,"skin/opacity/size");
        Expect(store.Load().PetSkin=="black" && store.Load().PetOpacity==0.55,"saved appearance reloads");
        Open(true,d=>d.PetOpacitySlider.Value=40,false);
        Expect(Math.Abs(preview.Opacity-0.55)<0.001 && !win.SaveButton.IsEnabled,"dismiss draft");
        Open(true,d=>d.PetOpacitySlider.Value=40,true);
        Click(win.CancelButton);
        Expect(Math.Abs(preview.Opacity-0.55)<0.001,"cancel preview");
        Open(false,d=>
        {
            Expect(d.Displays.Items.Count==2 && d.Summary.Text.Contains("Windows"),"display list and mixed fallback");
            Render(d,"display");
            Click(d.DetectMonitorButton);
            Wait(100);
            Expect(d.Displays.Items.Count==2 && d.DetectMonitorButton.IsEnabled,"redetect displays");
            d.WindowsMode.IsChecked=true;
        },true);
        Click(win.SaveButton);
        Expect(saved?.MonitorPowerMode == MonitorPowerMode.WindowsPowerMessage,"save display choice");
        Click(win.DarkTheme);
        Expect(app.Resources.MergedDictionaries.Any(d=>d.Source.OriginalString.Contains("Dark")) && store.Load().Theme=="system","live theme without persistence");
        Click(win.CancelButton);
        Expect(!win.SaveButton.IsEnabled,"theme cancel resets draft");
        Click(win.JapaneseLanguageButton);
        Click(win.DarkTheme);
        Click(win.SaveButton);
        Expect(saved?.Language=="ja-JP" && saved.Theme=="dark","language and theme");
        // Use the same controls and images for the two README guides.
        var coats = new System.Windows.Controls.StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255,244,223))
        };
        Open(true,d=>
        {
            Click(d.ResetButton);
            foreach (var radio in new[] {d.Orange, d.Black, d.Tuxedo})
            {
                radio.IsChecked=true;
                coats.Children.Add(new System.Windows.Controls.Image
                {
                    Source=d.PetPreview.Source, Width=168, Height=148, Margin=new Thickness(16)
                });
            }
        },false);
        coats.Measure(new System.Windows.Size(600,180));
        coats.Arrange(new Rect(0,0,600,180));
        Render(coats,"cats");
        Expect(coats.Children.OfType<System.Windows.Controls.Image>().Select(i=>i.Source).Distinct().Count()==3,"three distinct coat previews");
        foreach(var language in new[] {win.ChineseLanguageButton,win.EnglishLanguageButton})
        {
            Click(language);
            Click(win.LightTheme);
            win.TurnOffMonitorSwitch.IsChecked=true;
            Open(true,d=>
            {
                Click(d.ResetButton);
                d.PetOpacitySlider.Value=90;
                Wait(200);
                Render(d,language.Name+"-customize");
            },true);
            Click(win.SaveButton);
            Wait(210);
            Render(win,language.Name+"-settings");
            Open(false,d=>Render(d,language.Name+"-display"),false);
            Click(win.DarkTheme);
            Wait(230);
            var body=(System.Windows.Controls.Grid)win.ContentScroll.Parent;
            Expect(body.Background is RadialGradientBrush dark && dark.GradientStops[1].Color.R<100,"dark preview repaints the whole page");
            Render(win,language.Name+"-dark");
            Click(win.CancelButton);
            Expect(body.Background is RadialGradientBrush light && light.GradientStops[1].Color.R>200,"cancel restores light theme");
        }
        int captures=0;
        foreach(var lang in new[]{win.ChineseLanguageButton,win.EnglishLanguageButton,win.JapaneseLanguageButton})
        {
            Click(lang);
            foreach(string theme in new[]{"Light","Dark"})
            {
                Theme(theme);
                foreach(bool small in new[]{false,true})
                {
                    win.Width=small ? 760 : 1160;
                    win.Height=small ? 510 : 920;
                    win.AlwaysOnTopSwitch.IsChecked=true;
                    win.TurnOffMonitorSwitch.IsChecked=true;
                    win.ContentScroll.ScrollToTop();
                    Wait(255);
                    string name=$"view-{lang.Name}-{theme}-{small}";
                    Render(win,name);
                    Expect(win.DirtyStateText.TranslatePoint(new System.Windows.Point(win.DirtyStateText.ActualWidth,0),win).X <=
                        win.CancelButton.TranslatePoint(new System.Windows.Point(),win).X+1,"no footer overlap "+name);
                    if (small)
                    {
                        win.ContentScroll.ScrollToBottom();
                        Wait(70);
                        if(win.ContentScroll.VerticalOffset<=0) throw new Exception("No scroll");
                        Render(win,name+"-bottom");
                    }
                    captures++;
                    foreach(bool dress in new[]{true,false})
                    {
                        Open(dress,d=>
                        {
                            if(small) { d.Width=690; d.Height=510; }
                            Wait(45);
                            Render(d,name+(dress?"-cat":"-screen"));
                            captures++;
                        },false);
                    }
                }
            }
        }
        Expect(captures==36,"36 settings and dialog views");
        Click(win.CancelButton);
        desktop.Left=SystemParameters.WorkArea.Right-desktop.Width-2;
        desktop.Top=SystemParameters.WorkArea.Bottom-desktop.Height-2;
        double edgeX=desktop.Left,edgeY=desktop.Top;
        Open(true,d=>
        {
            d.Large.IsChecked=true;
            Expect(desktop.Left+desktop.Width<=SystemParameters.WorkArea.Right+1 &&
                   desktop.Top+desktop.Height<=SystemParameters.WorkArea.Bottom+1,"edge resize stays on screen");
        },false);
        Expect(Math.Abs(desktop.Left-edgeX)<1.1 && Math.Abs(desktop.Top-edgeY)<1.1,"edge resize cancel restores position");
        Open(true,d=>d.PetOpacitySlider.Value=35,true);
        win.Close();
        Expect(desktop.Opacity==0.90 && store.Load().PetOpacity==0.90,"main close reverts unsaved preview");
        desktop.Close();
        hw.Supported=false;
        state.Lock(true);
        monitor.DrainAsync().Wait();
        Expect(power.Last()==2,"mixed monitors fall back");
        state.Unlock();
        monitor.DrainAsync().Wait();
        Expect(power.Last()==-1,"wake after fallback");
        hw.Supported=true;
        state.Lock(true);
        hw.Started.Wait(800);
        state.Unlock();
        Expect(!keyboard.Locked && !monitor.DrainAsync().IsCompleted,"immediate keyboard recovery during slow DDC");
        monitor.DrainAsync().Wait();
        Expect(hw.Off==0 && power.Last()==-1,"stale hardware call cancelled");
        state.Lock(true);
        monitor.DrainAsync().Wait();
        Expect(hw.Off==1,"DDC shutdown");
        state.Unlock();
        state.Lock(false);
        monitor.DrainAsync().Wait();
        Expect(hw.Off==0 && keyboard.Locked,"wake drained on rapid relock");
        state.Unlock();
        state.DisplayOnly();
        monitor.DrainAsync().Wait();
        Expect(!keyboard.Locked && power.Last()==2,"screen only");
        Console.WriteLine("DONE");
    }
}
