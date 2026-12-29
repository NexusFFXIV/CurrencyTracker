using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Internal;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Transactions;
using CurrencyTrackerReborn.Utilities;
using CurrencyTrackerReborn.Windows;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using CurrencyTrackerReborn.Services;
using TinyPinyin;

namespace CurrencyTrackerReborn;

public sealed class Plugin : IDalamudPlugin
{
    public static string Name => "CurrencyTrackerReborn";
    
    public const  string COMMAND_NAME = "/ct";

    public CharacterInfo? CurrentCharacter { get; set; }
    public string         PlayerDataFolder => GetCurrentCharacterDataFolder();


    public          WindowSystem WindowSystem = new("CurrencyTrackerReborn");
    internal static Plugin       P            = null!;

    public Plugin(IDalamudPluginInterface pluginInterface)
    {
        P  = this;

        var migrationError = MigrateLegacyData(pluginInterface);
        Service.Init(pluginInterface);
        if (migrationError != null)
            DalamudServices.Instance().Log.Error($"Failed to migrate CurrencyTracker data: {migrationError}");

        DalamudServices.Instance().ClientState.Login  += HandleLogin;
        DalamudServices.Instance().ClientState.Logout += HandleLogout;
    }


    private static string? MigrateLegacyData(IDalamudPluginInterface pluginInterface)
    {
        var newDirectory = pluginInterface.ConfigDirectory;
        var parentDirectory = newDirectory.Parent;
        if (parentDirectory == null) return null;

        var legacyDirectory = new DirectoryInfo(Path.Combine(parentDirectory.FullName, "CurrencyTracker"));
        if (!legacyDirectory.Exists ||
            string.Equals(legacyDirectory.FullName, newDirectory.FullName, StringComparison.OrdinalIgnoreCase))
            return null;

        const string migrationMarker = ".currencytracker-migration-v1";
        var markerPath = Path.Combine(newDirectory.FullName, migrationMarker);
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

    private void HandleLogout(int type, int code)
    {
        CurrencyInfo.CurrencyAmountCache.Clear();
        CurrentCharacter = null;
    }

    private void HandleLogin()
    {
        CurrentCharacter = GetCurrentCharacter();

        if (Main.SelectedCurrencyID != 0)
            Main.currentTransactions = TransactionsHandler.LoadAllTransactions(Main.SelectedCurrencyID).ToDisplayTransaction();
    }

    public CharacterInfo? GetCurrentCharacter()
    {
        if (LocalPlayerState.ContentID == 0 ||
            !DalamudServices.Instance().ClientState.IsLoggedIn)
            return null;

        var playerName = LocalPlayerState.CharacterName;
        var serverName = GameState.HomeWorldData.Name.ToString();
        var contentID  = LocalPlayerState.ContentID;

        if (string.IsNullOrEmpty(playerName) || string.IsNullOrEmpty(serverName) || contentID == 0)
        {
            DalamudServices.Instance().Log.Error("Fail to load current character info");
            return null;
        }

        var dataFolderName = Path.Join(DalamudServices.Instance().PI.ConfigDirectory.FullName, $"{playerName}_{serverName}");

        if (CurrentCharacter != null &&
            (CurrentCharacter.ContentID == contentID ||
             CurrentCharacter.Name   == playerName &&
             CurrentCharacter.Server == serverName))
        {
            TransactionsHandler.EnsureCharacterDataReady(CurrentCharacter);
            return CurrentCharacter;
        }

        var existingCharacter =
            PluginConfig.Instance().CurrentActiveCharacter.FirstOrDefault(x => x.ContentID == contentID || x.Name == playerName && x.Server == serverName);

        if (existingCharacter != null)
        {
            existingCharacter.Server    = serverName;
            existingCharacter.Name      = playerName;
            existingCharacter.ContentID = contentID;
            CurrentCharacter            = existingCharacter;
            DalamudServices.Instance().Log.Debug("Successfully load current character info.");
        }
        else
        {
            CurrentCharacter = new CharacterInfo
            {
                Name      = playerName,
                Server    = serverName,
                ContentID = contentID
            };
            PluginConfig.Instance().CurrentActiveCharacter.Add(CurrentCharacter);
        }

        if (!Directory.Exists(dataFolderName))
        {
            Directory.CreateDirectory(dataFolderName);
            DalamudServices.Instance().Log.Debug("Successfully create character info directory.");
        }

        PluginConfig.Instance().Save();
        TransactionsHandler.EnsureCharacterDataReady(CurrentCharacter);

        return CurrentCharacter;
    }

    private string GetCurrentCharacterDataFolder()
    {
        CurrentCharacter ??= GetCurrentCharacter();

        if (CurrentCharacter == null) return string.Empty;

        var path = Path.Join
        (
            DalamudServices.Instance().PI.ConfigDirectory.FullName,
            $"{CurrentCharacter.Name}_{CurrentCharacter.Server}"
        );

        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
            DalamudServices.Instance().Log.Debug("Successfully create character info directory.");
        }

        return path;
    }

    public void Dispose()
    {
        DalamudServices.Instance().ClientState.Login  -= HandleLogin;
        DalamudServices.Instance().ClientState.Logout -= HandleLogout;

        DalamudServices.Instance().Command.RemoveHandler(COMMAND_NAME);

        Service.Uninit();
    }
}
