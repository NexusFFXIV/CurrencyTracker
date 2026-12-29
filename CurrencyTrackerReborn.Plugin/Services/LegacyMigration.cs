using Dalamud.Plugin;

namespace CurrencyTrackerReborn.Services;

/// <summary>Copies CurrencyTracker's existing config and character data into the renamed plugin directory.</summary>
internal static class LegacyMigration
{
    private const string MigrationMarker = ".currencytracker-migration-v1";

    public static string? Migrate(IDalamudPluginInterface pluginInterface)
    {
        var newDirectory = pluginInterface.ConfigDirectory;
        var parentDirectory = newDirectory.Parent;
        if (parentDirectory == null) return null;

        var legacyDirectory = new DirectoryInfo(Path.Combine(parentDirectory.FullName, "CurrencyTracker"));
        if (!legacyDirectory.Exists ||
            string.Equals(legacyDirectory.FullName, newDirectory.FullName, StringComparison.OrdinalIgnoreCase))
            return null;

        var markerPath = Path.Combine(newDirectory.FullName, MigrationMarker);
        if (File.Exists(markerPath)) return null;

        try
        {
            newDirectory.Create();
            foreach (var sourceFile in legacyDirectory.EnumerateFiles("*", SearchOption.AllDirectories))
            {
                var relativePath = Path.GetRelativePath(legacyDirectory.FullName, sourceFile.FullName);
                var destinationPath = Path.Combine(newDirectory.FullName, relativePath);
                var destinationDirectory = Path.GetDirectoryName(destinationPath);
                if (destinationDirectory != null) Directory.CreateDirectory(destinationDirectory);
                if (!File.Exists(destinationPath)) File.Copy(sourceFile.FullName, destinationPath);
            }

            File.WriteAllText(markerPath, "CurrencyTracker data migration completed.");
            return null;
        }
        catch (Exception exception)
        {
            return exception.Message;
        }
    }
}
