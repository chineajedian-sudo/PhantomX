using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace PhantomX.Services;

/// <summary>Global hotkey via RegisterHotKey, delivered through the window's message hook.</summary>
public sealed class HotkeyService : IDisposable
{
    const int Id = 0x5058, WM_HOTKEY = 0x0312;
    const uint MOD_NOREPEAT = 0x4000;

    HwndSource? _src;
    IntPtr _hwnd;
    bool _registered;

    public event Action? Pressed;

    public bool Register(Window window, int vk)
    {
        Unregister();
        _hwnd = new WindowInteropHelper(window).EnsureHandle();
        if (_src == null)
        {
            _src = HwndSource.FromHwnd(_hwnd);
            _src.AddHook(Hook);
        }
        _registered = RegisterHotKey(_hwnd, Id, MOD_NOREPEAT, (uint)vk);
        if (!_registered) Log.Write($"RegisterHotKey failed for vk 0x{vk:X} (error {Marshal.GetLastWin32Error()})");
        return _registered;
    }

    public void Unregister()
    {
        if (_registered) UnregisterHotKey(_hwnd, Id);
        _registered = false;
    }

    IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == Id) { Pressed?.Invoke(); handled = true; }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        Unregister();
        _src?.RemoveHook(Hook);
        _src = null;
    }

    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
}
