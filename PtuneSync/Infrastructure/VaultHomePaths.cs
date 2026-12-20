using System;
using System.IO;

namespace PtuneSync.Infrastructure;

/// <summary>Pure path rules for the vault home that requests pass in.</summary>
public static class VaultHomePaths
{
    public const string DbFileName = "ptune_sync.db";
    public static readonly string VaultWorkRelativePath = Path.Combine(".obsidian", "plugins", "ptune-task", "work");

    /// <summary>
    /// The form kept in LastVaultHome. It must match the home the AppLocal profile key
    /// is computed from, so it is only made absolute: stripping the work folder here
    /// would point the settings dialog at a different, empty profile.
    /// </summary>
    public static string ToRemembered(string vaultHome) => Path.GetFullPath(vaultHome);

    /// <summary>
    /// The vault root, used only to place the VaultWork database, so a home given as the
    /// work folder or the database file does not double the work path.
    /// </summary>
    public static string ToVaultRoot(string vaultHome)
    {
        var normalized = Path.GetFullPath(vaultHome);

        if (string.Equals(Path.GetFileName(normalized), DbFileName, StringComparison.OrdinalIgnoreCase))
        {
            normalized = Path.GetDirectoryName(normalized)
                ?? throw new InvalidOperationException($"Invalid database path: {vaultHome}");
        }

        var workPathSuffix = Path.DirectorySeparatorChar + VaultWorkRelativePath;
        if (normalized.EndsWith(workPathSuffix, StringComparison.OrdinalIgnoreCase))
        {
            var root = normalized[..^workPathSuffix.Length];
            return string.IsNullOrWhiteSpace(root)
                ? Path.GetPathRoot(normalized) ?? normalized
                : root;
        }

        return normalized;
    }
}
