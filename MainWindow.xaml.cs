using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using PhantomX.Models;
using PhantomX.Services;

namespace PhantomX;

public partial class MainWindow : Window
{
    readonly AppSettings _s = SettingsService.Current;
    readonly AutoClickerService _clicker;
    readonly HotkeyService _hotkey = new();
    readonly List<CleanTarget> _sys = CleanerService.SystemTargets();
    readonly List<CleanTarget> _rbx = CleanerService.RobloxTargets();
    readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromSeconds(2) };
    Storyboard? _fogAnim, _glowAnim;
    bool _capturing, _ready;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _s;
        _clicker = new AutoClickerService(_s);
        _clicker.RunningChanged += r => Dispatcher.Invoke(() => OnClickerChanged(r));

        SysList.ItemsSource = _sys;
        RbxList.ItemsSource = _rbx;

        (_s.ClickButton switch { "Right" => RbRight, "Middle" => RbMiddle, _ => RbLeft }).IsChecked = true;
        UpdateHotkeyText();
        EffectsState.Reduce = _s.ReduceEffects;

        _s.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AppSettings.ReduceEffects)) EffectsState.Reduce = _s.ReduceEffects;
            ApplyEffects();
        };
        EffectsState.Changed += () => Dispatcher.Invoke(ApplyEffects);

        Activated += (_, _) => EffectsState.WindowInactive = false;
        Deactivated += (_, _) => EffectsState.WindowInactive = true;
        StateChanged += (_, _) => EffectsState.WindowInactive = WindowState == WindowState.Minimized;

        _poll.Tick += (_, _) => PollRoblox();
        Loaded += OnLoaded;
        Closing += (_, _) => { _clicker.Stop(); _hotkey.Dispose(); };
        PreviewKeyDown += OnPreviewKeyDown;
        _ready = true;
    }

    void OnLoaded(object sender, RoutedEventArgs e)
    {
        _hotkey.Pressed += () => _clicker.Toggle();
        if (!_hotkey.Register(this, _s.HotkeyVk))
            HotkeyHint.Text = "Hotkey is taken by another app. Pick a different one.";
        PollRoblox();
        _poll.Start();
        BuildAnimations();
        ApplyEffects();
        PlayIntro();
    }

    // ---------- Navigation ----------
    void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        PnlClicker.Visibility = NavClicker.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PnlCleaner.Visibility = NavCleaner.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PnlRoblox.Visibility = NavRoblox.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PnlVisuals.Visibility = NavVisuals.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---------- Autoclicker ----------
    void BtnToggle_Click(object sender, RoutedEventArgs e) => _clicker.Toggle();

    void OnClickerChanged(bool running)
    {
        BtnToggle.Content = running ? "Stop" : "Start";
        ClickerStatus.Text = running ? "Running" : "Stopped";
        ClickerStatus.Foreground = running ? (System.Windows.Media.Brush)FindResource("Good") : (System.Windows.Media.Brush)FindResource("Text");
        SideStatus.Text = running ? "Clicking…" : "Idle";
    }

    void Button_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _s.ClickButton = (string)((RadioButton)sender).Content;
    }

    void UpdateHotkeyText()
    {
        var name = KeyInterop.KeyFromVirtualKey(_s.HotkeyVk).ToString();
        HotkeyName.Text = name;
        HotkeyHint.Text = $"Press {name} anywhere to toggle";
    }

    void BtnRebind_Click(object sender, RoutedEventArgs e)
    {
        _capturing = true;
        BtnRebind.Content = "Press a key…";
        Focus();
    }

    void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_capturing) return;
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        _capturing = false;
        BtnRebind.Content = "Rebind";
        if (key == Key.Escape) return;

        int vk = KeyInterop.VirtualKeyFromKey(key);
        if (_hotkey.Register(this, vk)) { _s.HotkeyVk = vk; UpdateHotkeyText(); }
        else
        {
            _hotkey.Register(this, _s.HotkeyVk);
            MessageBox.Show("That key is already claimed by another app.", "PhantomX");
        }
    }

    // ---------- Cleaner ----------
    async void BtnScan_Click(object sender, RoutedEventArgs e)
    {
        SetCleanerBusy(true, "Scanning…");
        var all = _sys.Concat(_rbx).ToList();
        await Task.Run(() => { foreach (var t in all) { long b = CleanerService.Scan(t); Dispatcher.Invoke(() => t.Bytes = b); } });
        UpdateTotal();
        SetCleanerBusy(false);
    }

    async void BtnClean_Click(object sender, RoutedEventArgs e)
    {
        var chosen = _sys.Concat(_rbx).Where(t => t.IsSelected).ToList();
        if (chosen.Count == 0) { CleanTotal.Text = "Nothing selected"; return; }
        if (MessageBox.Show($"Delete files in {chosen.Count} location(s)? Locked files are skipped.",
                "PhantomX", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        SetCleanerBusy(true, "Cleaning…");
        long freed = await Task.Run(() =>
        {
            long sum = 0;
            foreach (var t in chosen)
            {
                sum += CleanerService.Clean(t);
                long left = CleanerService.Scan(t);
                Dispatcher.Invoke(() => t.Bytes = left);
            }
            return sum;
        });
        CleanTotal.Text = $"Freed {CleanerService.FormatBytes(freed)}";
        SetCleanerBusy(false);
    }

    void UpdateTotal() =>
        CleanTotal.Text = CleanerService.FormatBytes(_sys.Concat(_rbx).Where(t => t.IsSelected).Sum(t => t.Bytes));

    void SetCleanerBusy(bool busy, string? text = null)
    {
        BtnScan.IsEnabled = BtnClean.IsEnabled = !busy;
        if (text != null) CleanTotal.Text = text;
    }

    // ---------- Roblox ----------
    void BtnLaunch_Click(object sender, RoutedEventArgs e) => RobloxService.Launch();

    void PollRoblox()
    {
        bool running = RobloxService.IsRunning();
        EffectsState.RobloxRunning = running;
        RobloxStatus.Text = running ? "Running" : "Not running";
    }

    // ---------- Effects ----------
    void BuildAnimations()
    {
        var drift = new DoubleAnimation(0, 260, TimeSpan.FromSeconds(18)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() };
        _fogAnim = new Storyboard();
        Storyboard.SetTarget(drift, FogShift);
        Storyboard.SetTargetProperty(drift, new PropertyPath(System.Windows.Media.TranslateTransform.XProperty));
        _fogAnim.Children.Add(drift);

        var pulse = new DoubleAnimation(6, 22, TimeSpan.FromSeconds(2.4)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() };
        _glowAnim = new Storyboard();
        Storyboard.SetTarget(pulse, TitleGlow);
        Storyboard.SetTargetProperty(pulse, new PropertyPath(System.Windows.Media.Effects.DropShadowEffect.BlurRadiusProperty));
        _glowAnim.Children.Add(pulse);
    }

    void ApplyEffects()
    {
        if (_fogAnim == null || _glowAnim == null) return;
        bool on = EffectsState.Active;

        bool fog = on && _s.Fog;
        FogLayer.Visibility = fog ? Visibility.Visible : Visibility.Collapsed;
        if (fog) _fogAnim.Begin(this, true); else _fogAnim.Stop(this);

        VignetteLayer.Visibility = on && _s.Vignette ? Visibility.Visible : Visibility.Collapsed;

        bool glow = on && _s.TitleDrip;
        if (glow) _glowAnim.Begin(this, true); else { _glowAnim.Stop(this); TitleGlow.BlurRadius = 8; }
    }

    void PlayIntro()
    {
        if (_s.SkipIntro || _s.ReduceEffects) { Intro.Visibility = Visibility.Collapsed; return; }
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(900)) { BeginTime = TimeSpan.FromMilliseconds(700) };
        fade.Completed += (_, _) => Intro.Visibility = Visibility.Collapsed;
        Intro.BeginAnimation(OpacityProperty, fade);
    }
}
