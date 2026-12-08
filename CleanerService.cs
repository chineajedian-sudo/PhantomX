using PhantomX.Models;

namespace PhantomX.Services;

public static class CleanerService
{
    // Skip junctions/symlinks so we never follow a link out of the target folder.
    static readonly EnumerationOptions Opts = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
    };

    static string Local => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static string Win => Environment.GetFolderPath(Environment.SpecialFolder.Windows);
    static string Combine(params string[] p) => System.IO.Path.Combine(p);

    public static List<CleanTarget> SystemTargets() => new()
    {
        new() { Name = "User temp", Description = "Per-user temporary files", Path = System.IO.Path.GetTempPath() },
        new() { Name = "Windows temp", Description = "System temp folder (needs admin for full access)", Path = Combine(Win, "Temp") },
        new() { Name = "Prefetch", Description = "Application launch cache (needs admin)", Path = Combine(Win, "Prefetch") },
        new() { Name = "Windows Update cache", Description = "Downloaded update files (needs admin)", Path = Combine(Win, "SoftwareDistribution", "Download") },
        new() { Name = "Thumbnail cache", Description = "Explorer thumbnail databases", Path = Combine(Local, "Microsoft", "Windows", "Explorer"), Pattern = "thumbcache_*.db" },
        new() { Name = "Crash dumps", Description = "Application crash dumps", Path = Combine(Local, "CrashDumps") },
    };

    public static List<CleanTarget> RobloxTargets() => new()
    {
        new() { Name = "Roblox logs", Description = "Client log files", Path = Combine(Local, "Roblox", "logs") },
        new() { Name = "Roblox downloads", Description = "Installer and download leftovers", Path = Combine(Local, "Roblox", "Downloads") },
        new() { Name = "Roblox temp cache", Description = "Cached assets in the temp folder", Path = Combine(System.IO.Path.GetTempPath(), "Roblox") },
    };

    public static long Scan(CleanTarget t)
    {
        if (!Directory.Exists(t.Path)) return 0;
        long total = 0;
        try
        {
            foreach (var f in new DirectoryInfo(t.Path).EnumerateFiles(t.Pattern, Opts))
            {
                try { total += f.Length; } catch { }
            }
        }
        catch (Exception ex) { Log.Write($"Scan failed for {t.Path}: {ex.Message}"); }
        return total;
    }

    /// <summary>Deletes what it can, skips anything locked or protected, returns bytes freed.</summary>
    public static long Clean(CleanTarget t)
    {
        if (!Directory.Exists(t.Path)) return 0;
        long freed = 0;
        try
        {
            foreach (var f in new DirectoryInfo(t.Path).EnumerateFiles(t.Pattern, Opts))
            {
                try { long len = f.Length; f.Delete(); freed += len; } catch { /* in use or protected */ }
            }

            if (t.Pattern == "*")
            {
                foreach (var d in Directory.EnumerateDirectories(t.Path, "*", Opts).OrderByDescending(x => x.Length))
                {
                    try { if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch { }
                }
            }
        }
        catch (Exception ex) { Log.Write($"Clean failed for {t.Path}: {ex.Message}"); }

        Log.Write($"Cleaned {t.Name}: {FormatBytes(freed)}");
        return freed;
    }

    public static string FormatBytes(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double v = bytes; int i = 0;
        while (v >= 1024 && i < units.Length - 1) { v /= 1024; i++; }
        return $"{v:0.#} {units[i]}";
    }
}
