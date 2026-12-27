using System;
using System.IO;
using Wander.Services;
using Xunit;

namespace Wander.Tests;

public class InstallerTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("wander-install").FullName;
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    [Fact]
    public void A_downloaded_Wander_offers_to_install_itself_and_the_installed_one_never_does()
    {
        string downloads = Path.Combine(_dir, "Downloads"), exe = Path.Combine(downloads, "Wander.exe"), kept = Path.Combine(_dir, "Tools", "Wander.exe");
        Assert.True(Installer.ShouldOffer(exe, "", true, downloads));
        Assert.True(Installer.ShouldOffer(exe, "", false, downloads));       // used from Downloads by an earlier version
        Assert.True(Installer.ShouldOffer(exe, kept, false, downloads));     // downloaded again
        Assert.True(Installer.ShouldOffer(kept, "", true, downloads));
        Assert.False(Installer.ShouldOffer(kept, "", false, downloads));     // the user put it there long ago
        Assert.False(Installer.ShouldOffer(kept, kept, true, downloads));    // installed
        Assert.False(Installer.ShouldOffer(exe, exe, false, downloads));     // "Not now"
        Directory.CreateDirectory(downloads);
        File.WriteAllText(Path.Combine(downloads, "portable.txt"), "");
        Assert.False(Installer.ShouldOffer(exe, "", true, downloads));
    }

    [Fact]
    public void The_copy_is_whole_and_replaces_an_older_one()
    {
        string folder = Installer.FolderIn(_dir), target = Path.Combine(folder, "Wander.exe");
        Assert.Equal(folder, Installer.FolderIn(folder));
        Assert.Equal(target, Installer.CopyTo(folder));
        File.WriteAllText(target, "old");
        Assert.Equal(target, Installer.CopyTo(folder));
        Assert.Equal(File.ReadAllBytes(Environment.ProcessPath!), File.ReadAllBytes(target));
        Assert.False(File.Exists(target + ".download"));
    }
}
