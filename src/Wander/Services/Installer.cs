using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Wander.Core;

namespace Wander.Services;

/// <summary>
/// The first start of a downloaded Wander.exe copies it to a folder where it stays (see <see cref="Views.InstallWindow"/>): emptying the
/// Downloads folder no longer deletes the Wander in use. No administrator rights: the folder proposed belongs to the user, and updates can write in it.
/// </summary>
public static class Installer
{
    public static string DefaultFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Wander");

    private static string Shortcut => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Wander.lnk");

    internal static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>At the very first start, and from a folder that people empty. Never for the copy that was installed or that the user chose to keep where it is, nor in portable mode.</summary>
    internal static bool ShouldOffer(string exe, string installedAt, bool firstStart, params string[] emptied)
    {
        if (Same(exe, installedAt) || File.Exists(Path.Combine(Path.GetDirectoryName(exe) ?? "", "portable.txt"))) return false;
        return firstStart || emptied.Any(d => d.Length > 0 && PathUtil.IsSubPath(d, exe));
    }

    /// <summary>A folder picked by the user receives a "Wander" folder, unless it is one already.</summary>
    internal static string FolderIn(string picked) =>
        Same(Path.GetFileName(Path.TrimEndingDirectorySeparator(picked)), "Wander") ? picked : Path.Combine(picked, "Wander");

    /// <summary>Copies the running program there and gives the path of the copy. A Wander.exe already there is replaced, even if it runs.</summary>
    internal static string CopyTo(string folder)
    {
        Directory.CreateDirectory(folder);
        string target = Path.Combine(Path.GetFullPath(folder), "Wander.exe"), part = target + ".download";
        if (Same(target, Environment.ProcessPath ?? "")) return target;
        AdminCompanion.CopyRunningProgram(part);
        if (File.Exists(target)) Updater.Install(part, target); else File.Move(part, target);
        return target;
    }

    /// <summary>Copies Wander, adds it to the Start menu and starts the copy, which waits for this one to close.</summary>
    public static void Install(string folder)
    {
        string target = CopyTo(folder);
        ShellExtras.CreateShortcut(Shortcut, target, out _);
        if (!Same(target, Environment.ProcessPath ?? ""))
            Process.Start(new ProcessStartInfo(target, $"--wait-pid {Environment.ProcessId}") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(target) })?.Dispose();
        AppSettings.Current.InstalledAt = target;
        AppSettings.Notify(raise: false);
    }

    /// <summary>"Start with Windows" follows the installed copy: it still pointed at the downloaded file.</summary>
    public static void TakeOverStartup(string exe)
    {
        if (Same(exe, AppSettings.Current.InstalledAt) && StartupRegistration.Command() is { } c && !Same(CheckUp.ProgramOf(c) ?? "", exe)) StartupRegistration.Set(true);
    }

    /// <summary>Removes the Start menu shortcut, only if it leads to this Wander.</summary>
    public static void RemoveShortcut()
    {
        try { if (File.Exists(Shortcut) && Same(FileLauncher.ShortcutTarget(Shortcut) ?? "", Environment.ProcessPath ?? "")) File.Delete(Shortcut); }
        catch { }
    }
}
