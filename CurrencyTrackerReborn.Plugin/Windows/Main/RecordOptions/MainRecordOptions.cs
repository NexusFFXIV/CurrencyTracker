using System;
using System.Linq;
using CurrencyTrackerReborn.Internal;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Transactions;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Components;
using CurrencyTrackerReborn.Services;

namespace CurrencyTrackerReborn.Windows;

public partial class Main
{
    private string exportFileName = string.Empty;
    private int    mergeThreshold;

    private void RecordOptionsUI()
    {
        RecordSettingsUI();
        ImGui.SameLine();
        MergeTransactionUI();
        ImGui.SameLine();
        ExportDataUI();
        ImGui.SameLine();
        BackupUI();
    }

    private void RecordSettingsUI()
    {
        if (ImGuiComponents.IconButtonWithText(FontAwesomeIcon.Cog, Service.Lang.GetText("Settings")))
            PluginWindowManager.Instance().Get<Settings>().IsOpen ^= true;
        ImGuiOm.TooltipHover(Service.Lang.GetText("Settings"));
    }

    private void MergeTransactionUI()
    {
        ImGui.BeginDisabled(SelectedCurrencyID == 0 || currentTransactions.Count <= 1);
        if (ImGuiComponents.IconButtonWithText(FontAwesomeIcon.ObjectGroup, Service.Lang.GetText("Merge"))) ImGui.OpenPopup("MergeTransactions");
        ImGuiOm.TooltipHover(Service.Lang.GetText("Merge"));
        ImGui.EndDisabled();

        using (var popup = ImRaii.Popup("MergeTransactions"))
        {
            if (popup.Success)
            {
                ImGui.TextColored(ImGuiColors.DalamudYellow, Service.Lang.GetText("ManualMerge"));

                ImGui.Text(Service.Lang.GetText("Threshold"));

                ImGui.SameLine();
                ImGui.SetNextItemWidth(150f);
                if (ImGui.InputInt("##MergeThreshold", ref mergeThreshold, 100, 100, flags: ImGuiInputTextFlags.EnterReturnsTrue))
                    mergeThreshold = Math.Max(0, mergeThreshold);

                ImGui.SameLine();
                ImGuiOm.HelpMarker($"{Service.Lang.GetText("MergeTransactionsHelp3")}");

                if (ImGui.Button(Service.Lang.GetText("TwoWayMerge"))) MergeTransactionHandler(false);
                ImGuiOm.TooltipHover(Service.Lang.GetText("TwoWayMerge"));

                ImGui.SameLine();
                if (ImGui.Button(Service.Lang.GetText("OneWayMerge"))) MergeTransactionHandler(true);
                ImGuiOm.TooltipHover(Service.Lang.GetText("OneWayMerge"));
            }
        }
    }

    private void MergeTransactionHandler(bool oneWay)
    {
        var threshold  = mergeThreshold == 0 ? int.MaxValue : mergeThreshold;
        var mergeCount = TransactionsHandler.MergeTransactionsByLocationAndThreshold(SelectedCurrencyID, threshold, oneWay);

        if (mergeCount > 0)
            DalamudServices.Instance().Chat.Print($"{Service.Lang.GetText("MergeTransactionsHelp1", mergeCount)}");
        else
            DalamudServices.Instance().Chat.PrintError(Service.Lang.GetText("TransactionsHelp"));

        UpdateTransactions(SelectedCurrencyID, currentView, currentViewID);
    }

    private void ExportDataUI()
    {
        ImGui.BeginDisabled(SelectedCurrencyID == 0 || currentTransactions.Count <= 0);
        if (ImGuiComponents.IconButtonWithText(FontAwesomeIcon.FileExport, Service.Lang.GetText("Export"))) ImGui.OpenPopup("ExportFileRename");
        ImGuiOm.TooltipHover(Service.Lang.GetText("Export"));
        ImGui.EndDisabled();

        using var popup = ImRaii.Popup("ExportFileRename");

        if (popup.Success)
        {
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(ImGuiColors.DalamudYellow, $"{Service.Lang.GetText("ExportFileType")}:");

            var exportDataFileType = PluginConfig.Instance().ExportDataFileType;
            ImGui.SameLine();

            if (ImGui.RadioButton(".csv", ref exportDataFileType, 0))
            {
                PluginConfig.Instance().ExportDataFileType = 0;
                PluginConfig.Instance().Save();
            }

            ImGui.SameLine();

            if (ImGui.RadioButton(".md", ref exportDataFileType, 1))
            {
                PluginConfig.Instance().ExportDataFileType = 1;
                PluginConfig.Instance().Save();
            }

            var nowTime = DateTime.Now.ToString("yyyy-MM-dd--HH-mm-ss");

            ImGui.TextColored(ImGuiColors.DalamudYellow, Service.Lang.GetText("FileRenameLabel") + $"({Service.Lang.GetText("PressEnterToConfirm")})");

            ImGui.SetNextItemWidth(200f);

            if (ImGui.InputText("###ExportFileNameInput", ref exportFileName, 64, ImGuiInputTextFlags.EnterReturnsTrue))
            {
                if (currentTransactions.Count == 0) return;

                var selectedTransactions = currentTransactions
                    .Select(x => x.Transaction)
                    .OrderBy(x => x.TimeStamp)
                    .ToList();
                DalamudServices.Instance().Chat.Print
                (
                    $"{Service.Lang.GetText("ExportFileMessage")} {TransactionsHandler.ExportData(selectedTransactions, exportFileName, SelectedCurrencyID, exportDataFileType)}"
                );
            }

            ImGuiOm.TooltipHover($"{Service.Lang.GetText("FileRenameHelp1")} {PluginConfig.Instance().AllCurrencies[SelectedCurrencyID]}_{nowTime}.csv");

            ImGui.SameLine();
            ImGui.Text($"_{PluginConfig.Instance().AllCurrencies[SelectedCurrencyID]}_{nowTime}{(exportDataFileType == 0 ? ".csv" : ".md")}");
        }
    }
}
