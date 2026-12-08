using System.Diagnostics;

namespace PhantomX.Services;

public static class RobloxService
{
    public static bool IsRunning()
    {
        var procs = Process.GetProcessesByName("RobloxPlayerBeta");
        try { return procs.Length > 0; }
        finally { foreach (var p in procs) p.Dispose(); }
    }

    /// <summary>
    /// PHASE 1 STUB: hands off to the roblox:// protocol if Roblox registered it, otherwise opens roblox.com.
    /// The real install/update/repair/rollback pipeline is Phase 3.
    /// </summary>
    public static void Launch()
    {
        try { Process.Start(new ProcessStartInfo("roblox://") { UseShellExecute = true }); }
        catch (Exception ex)
        {
            Log.Write("roblox:// launch failed: " + ex.Message);
            try { Process.Start(new ProcessStartInfo("https://www.roblox.com/home") { UseShellExecute = true }); }
            catch (Exception ex2) { Log.Write("Browser fallback failed: " + ex2.Message); }
        }
    }
}
