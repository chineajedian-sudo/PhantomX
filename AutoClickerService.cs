using System.Diagnostics;
using System.Runtime.InteropServices;
using PhantomX.Models;

namespace PhantomX.Services;

/// <summary>
/// Autoclicker using SendInput on a dedicated high-priority thread.
/// Each cycle: press, hold for (period x duty%), release, wait out the rest of the period.
/// Settings are read live, so sliders take effect immediately.
/// </summary>
public sealed class AutoClickerService
{
    readonly AppSettings _s;
    CancellationTokenSource? _cts;
    Thread? _thread;
    long _lastFocusCheck;
    bool _lastFocus;

    public event Action<bool>? RunningChanged;
    public bool Running => _cts != null;

    public AutoClickerService(AppSettings settings) => _s = settings;

    public void Toggle() { if (Running) Stop(); else Start(); }

    public void Start()
    {
        if (Running) return;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        _thread = new Thread(() => Loop(token)) { IsBackground = true, Name = "PhantomClick", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
        RunningChanged?.Invoke(true);
    }

    public void Stop()
    {
        if (_cts == null) return;
        _cts.Cancel();
        _thread?.Join(300);
        _cts.Dispose();
        _cts = null;
        RunningChanged?.Invoke(false);
    }

    void Loop(CancellationToken ct)
    {
        timeBeginPeriod(1);
        var rng = new Random();
        var sw = Stopwatch.StartNew();
        try
        {
            while (!ct.IsCancellationRequested)
            {
                if (_s.OnlyWhenRobloxFocused && !RobloxFocused(sw)) { Thread.Sleep(40); continue; }

                var (down, up) = Flags(_s.ClickButton);
                double period = 1000.0 / Math.Clamp(_s.Cps, 1, 100);
                double hold = period * Math.Clamp(_s.DutyCycle, 1, 99) / 100.0;
                double jitter = _s.Humanize ? (rng.NextDouble() * 2 - 1) * period * 0.15 : 0;
                double start = sw.Elapsed.TotalMilliseconds;

                Send(down);
                try { WaitUntil(sw, start + hold, ct); }
                finally { Send(up); } // never leave a button stuck down

                WaitUntil(sw, start + period + jitter, ct);
            }
        }
        finally { timeEndPeriod(1); }
    }

    static void WaitUntil(Stopwatch sw, double targetMs, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            double remain = targetMs - sw.Elapsed.TotalMilliseconds;
            if (remain <= 0) return;
            if (remain > 2) Thread.Sleep(1); else Thread.SpinWait(60);
        }
    }

    bool RobloxFocused(Stopwatch sw)
    {
        long now = sw.ElapsedMilliseconds;
        if (now - _lastFocusCheck < 100) return _lastFocus; // avoid allocating Process objects at 100 CPS
        _lastFocusCheck = now;

        _lastFocus = false;
        var h = GetForegroundWindow();
        if (h == IntPtr.Zero) return false;
        GetWindowThreadProcessId(h, out uint pid);
        try
        {
            using var p = Process.GetProcessById((int)pid);
            _lastFocus = p.ProcessName.StartsWith("RobloxPlayer", StringComparison.OrdinalIgnoreCase);
        }
        catch { }
        return _lastFocus;
    }

    static (uint down, uint up) Flags(string button) => button switch
    {
        "Right" => (0x0008u, 0x0010u),
        "Middle" => (0x0020u, 0x0040u),
        _ => (0x0002u, 0x0004u),
    };

    static void Send(uint flag)
    {
        var input = new INPUT { type = 0, U = new InputUnion { mi = new MOUSEINPUT { dwFlags = flag } } };
        SendInput(1, ref input, Marshal.SizeOf<INPUT>());
    }

    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public InputUnion U; }

    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; }

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, ref INPUT input, int size);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
}
