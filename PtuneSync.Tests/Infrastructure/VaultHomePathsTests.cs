using System.IO;
using PtuneSync.Infrastructure;

namespace PtuneSync.Tests.Infrastructure;

public class VaultHomePathsTests
{
    private static readonly string VaultRoot = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "vault"));
    private static readonly string WorkDir = Path.Combine(VaultRoot, ".obsidian", "plugins", "ptune-task", "work");

    [Fact]
    public void ToRemembered_KeepsWorkFolder()
    {
        // ptune-task passes the work folder as home, and the AppLocal profile key is
        // computed from it as is; stripping it would show an empty profile's database.
        Assert.Equal(WorkDir, VaultHomePaths.ToRemembered(WorkDir));
    }

    [Fact]
    public void ToRemembered_MakesRelativePathAbsolute()
    {
        Assert.Equal(Path.GetFullPath("vault"), VaultHomePaths.ToRemembered("vault"));
    }

    [Fact]
    public void ToVaultRoot_StripsWorkFolder()
    {
        Assert.Equal(VaultRoot, VaultHomePaths.ToVaultRoot(WorkDir));
    }

    [Fact]
    public void ToVaultRoot_StripsDatabaseFileAndWorkFolder()
    {
        Assert.Equal(VaultRoot, VaultHomePaths.ToVaultRoot(Path.Combine(WorkDir, "ptune_sync.db")));
    }

    [Fact]
    public void ToVaultRoot_KeepsVaultRoot()
    {
        Assert.Equal(VaultRoot, VaultHomePaths.ToVaultRoot(VaultRoot));
    }
}
