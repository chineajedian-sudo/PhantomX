using PhantomX.Models;

namespace PhantomX.Services;

public static class CleanerService
{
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

    static bool IsLink(FileSystemInfo i) => (i.Attributes & FileAttributes.ReparsePoint) != 0;

    /// <summary>Walks a folder tree without following junctions/symlinks. Inaccessible folders are skipped.</summary>
    static List<DirectoryInfo> Walk(string root)
    {
        var result = new List<DirectoryInfo>();
        var stack = new Stack<DirectoryInfo>();
        stack.Push(new DirectoryInfo(root));
        while (stack.Count > 0)
        {
            var dir = stack.Pop();
            result.Add(dir);
            DirectoryInfo[] subs;
            try { subs = dir.GetDirectories(); } catch { continue; }
            foreach (var s in subs) if (!IsLink(s)) stack.Push(s);
        }
        return result;
    }

    static List<FileInfo> Files(CleanTarget t)
    {
        var list = new List<FileInfo>();
        foreach (var d in Walk(t.Path))
        {
            FileInfo[] files;
            try { files = d.GetFiles(t.Pattern); } catch { continue; }
            foreach (var f in files) if (!IsLink(f)) list.Add(f);
        }
        return list;
    }

    public static long Scan(CleanTarget t)
    {
        if (!Directory.Exists(t.Path)) return 0;
        long total = 0;
        try
        {
            foreach (var f in Files(t))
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
            foreach (var f in Files(t))
            {
                try { long len = f.Length; f.Delete(); freed += len; } catch { /* in use or protected */ }
            }

            if (t.Pattern == "*")
            {
                // Remove empty subfolders, deepest first. Never remove the target folder itself.
                foreach (var d in Walk(t.Path).Where(x => !string.Equals(x.FullName, t.Path.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
                                              .OrderByDescending(x => x.FullName.Length))
                {
                    try { if (!d.EnumerateFileSystemInfos().Any()) d.Delete(); } catch { }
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
