using System;
using System.Collections.Generic;
using System.IO;
using CurrencyTrackerReborn.Internal;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Manager.Transactions;
using CurrencyTrackerReborn.Trackers.Components;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Components;

namespace CurrencyTrackerReborn.Windows;

public partial class Main
{
    private static void BackupUI()
    {
        if (ImGuiComponents.IconButtonWithText(FontAwesomeIcon.Save, Service.Lang.GetText("Backup")))
            ImGui.OpenPopup("BackupUI");
        ImGuiOm.TooltipHover(Service.Lang.GetText("Backup"));

        if (ImGui.BeginPopup("BackupUI"))
        {
            ManualBackupUI();
            AutoBackupUI();
            MaxBackupFileUI();

            ImGui.EndPopup();
        }
    }

    private static void ManualBackupUI()
    {
        ImGui.TextColored(ImGuiColors.DalamudYellow, Service.Lang.GetText("ManualBackup"));
        ImGui.Separator();

        if (ImGui.Button(Service.Lang.GetText("BackupCurrentCharacter")))
        {
            var filePath =
                TransactionsHandler.BackupTransactions(P.PlayerDataFolder, PluginConfig.Instance().MaxBackupFilesCount);
            DalamudServices.Instance().Chat.Print(Service.Lang.GetText("BackupHelp4", filePath));
        }
        ImGuiOm.TooltipHover(Service.Lang.GetText("BackupCurrentCharacter"));

        ImGui.SameLine();

        if (ImGui.Button(Service.Lang.GetText("BackupAllCharacter")))
        {
            var failCharacters = new List<string>();
            var successCount   = 0;

            foreach (var character in PluginConfig.Instance().CurrentActiveCharacter)
            {
                var backupPath = Path.Join
                (
                    DalamudServices.Instance().PI.ConfigDirectory.FullName,
                    $"{character.Name}_{character.Server}"
                );
                if (string.IsNullOrEmpty
                    (
                        TransactionsHandler.BackupTransactions(backupPath, PluginConfig.Instance().MaxBackupFilesCount)
                    ))
                    failCharacters.Add($"{character.Name}@{character.Server}");
                else successCount++;
            }

            DalamudServices.Instance().Chat.Print
            (
                Service.Lang.GetText("BackupHelp1", successCount) +
                (failCharacters.Count != 0 ? Service.Lang.GetText("BackupHelp2", failCharacters.Count) : "")
            );

            if (failCharacters.Count != 0)
            {
                DalamudServices.Instance().Chat.PrintError(Service.Lang.GetText("BackupHelp3"));
                foreach (var chara in failCharacters) DalamudServices.Instance().Chat.PrintError(chara);
            }
        }
        ImGuiOm.TooltipHover(Service.Lang.GetText("BackupAllCharacter"));
    }

    private static void AutoBackupUI()
    {
        var autoSaveEnabled = ComponentManager.TryGet<AutoSave>(out var component) && component.Initialized;

        var autoBackupText = Service.Lang.GetText("AutoBackup");

        if (autoSaveEnabled)
        {
            var countdown = AutoSave.NextAutoSaveTime - DateTime.Now;
            autoBackupText =
                $"{Service.Lang.GetText("AutoBackup")} ({(countdown.TotalHours < 1 ? countdown.ToString(@"mm\:ss") : countdown.ToString(@"hh\:mm\:ss"))})";
        }

        ImGui.TextColored(autoSaveEnabled ? ImGuiColors.DalamudYellow : ImGuiColors.DalamudGrey, autoBackupText);
        ImGuiOm.TooltipHover(Service.Lang.GetText("BackupHelp7"));

        if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
        {
            if (component.Initialized)
                ComponentManager.Unload(component);
            else
                ComponentManager.Load(component);

            PluginConfig.Instance().Save();
        }

        if (autoSaveEnabled)
        {
            ImGui.Separator();

            ImGui.AlignTextToFramePadding();
            ImGui.Text("");

            ImGui.SameLine(5f);
            AutoSaveRadioButton("BackupCurrentCharacter", 0);

            ImGui.SameLine();
            AutoSaveRadioButton("BackupAllCharacter", 1);

            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(ImGuiColors.DalamudYellow, $"{Service.Lang.GetText("Interval")}:");

            var autoSaveInterval = PluginConfig.Instance().AutoSaveInterval;
            ImGui.SameLine();
            ImGui.SetNextItemWidth(140f);

            if (ImGui.InputInt(Service.Lang.GetText("Minutes"), ref autoSaveInterval, 5, 10))
            {
                PluginConfig.Instance().AutoSaveInterval = Math.Max(autoSaveInterval, 5);
                PluginConfig.Instance().Save();

                AutoSave.LastAutoSaveTime = DateTime.Now;
                AutoSave.NextAutoSaveTime = AutoSave.LastAutoSaveTime + TimeSpan.FromMinutes(PluginConfig.Instance().AutoSaveInterval);
            }

            var isNotification = PluginConfig.Instance().AutoSaveMessage;

            if (ImGui.Checkbox(Service.Lang.GetText("BackupHelp5"), ref isNotification))
            {
                PluginConfig.Instance().AutoSaveMessage = isNotification;
                PluginConfig.Instance().Save();
            }
        }
    }

    private static void AutoSaveRadioButton(string textKey, int mode)
    {
        var isSelected = PluginConfig.Instance().AutoSaveMode == mode;
        ImGui.RadioButton(Service.Lang.GetText(textKey), isSelected);

        if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
        {
            PluginConfig.Instance().AutoSaveMode = mode;
            PluginConfig.Instance().Save();
        }
    }

    private static void MaxBackupFileUI()
    {
        ImGui.TextColored(ImGuiColors.DalamudYellow, $"{Service.Lang.GetText("MaxBackupFiles")}:");
        ImGui.Separator();

        var maxBackupFilesCount = PluginConfig.Instance().MaxBackupFilesCount;
        ImGui.SetNextItemWidth(210f);

        if (ImGui.InputInt("", ref maxBackupFilesCount))
        {
            maxBackupFilesCount                = Math.Max(maxBackupFilesCount, 0);
            PluginConfig.Instance().MaxBackupFilesCount = maxBackupFilesCount;
            PluginConfig.Instance().Save();
        }

        ImGuiOm.HelpMarker(Service.Lang.GetText("BackupHelp6"));
    }
}
