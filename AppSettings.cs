namespace PhantomX.Models;

/// <summary>Everything the user can change. Saved as JSON in %LocalAppData%\PhantomX\settings.json.</summary>
public sealed class AppSettings : ObservableObject
{
    double _cps = 12, _duty = 50;
    string _button = "Left";
    bool _humanize, _onlyRoblox = true, _fog = true, _vignette = true, _drip = true, _skipIntro, _reduce;
    int _vk = 0x75; // F6

    // Autoclicker
    public double Cps { get => _cps; set => Set(ref _cps, Math.Clamp(value, 1, 100)); }
    public double DutyCycle { get => _duty; set => Set(ref _duty, Math.Clamp(value, 1, 99)); }
    public string ClickButton { get => _button; set => Set(ref _button, value); }
    public bool Humanize { get => _humanize; set => Set(ref _humanize, value); }
    public bool OnlyWhenRobloxFocused { get => _onlyRoblox; set => Set(ref _onlyRoblox, value); }
    public int HotkeyVk { get => _vk; set => Set(ref _vk, value); }

    // Visuals
    public bool Fog { get => _fog; set => Set(ref _fog, value); }
    public bool Vignette { get => _vignette; set => Set(ref _vignette, value); }
    public bool TitleDrip { get => _drip; set => Set(ref _drip, value); }
    public bool SkipIntro { get => _skipIntro; set => Set(ref _skipIntro, value); }
    public bool ReduceEffects { get => _reduce; set => Set(ref _reduce, value); }
}
