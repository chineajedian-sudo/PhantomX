namespace PhantomX.Services;

/// <summary>
/// Single switch for every ambient effect (fog, idle glow, glitch, drips).
/// Effects run only when Active: not reduced, Roblox not running, window focused and visible.
/// </summary>
public static class EffectsState
{
    static bool _reduce, _robloxRunning, _windowInactive;
    public static event Action? Changed;

    public static bool Reduce { get => _reduce; set => Update(ref _reduce, value); }
    public static bool RobloxRunning { get => _robloxRunning; set => Update(ref _robloxRunning, value); }
    public static bool WindowInactive { get => _windowInactive; set => Update(ref _windowInactive, value); }

    public static bool Active => !_reduce && !_robloxRunning && !_windowInactive;

    static void Update(ref bool field, bool value)
    {
        if (field == value) return;
        field = value;
        Changed?.Invoke();
    }
}
