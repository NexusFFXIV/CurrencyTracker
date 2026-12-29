using System.Threading.Tasks;
using CurrencyTrackerReborn.Internal;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Langs;
using CurrencyTrackerReborn.Utilities;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Components;
using Dalamud.Utility;
using CurrencyTrackerReborn.Services;
using LanguageManager = CurrencyTrackerReborn.Manager.Langs.LanguageManager;

namespace CurrencyTrackerReborn.Windows;

public partial class Main
{
    internal bool isLangDownloading;
    internal bool isLangDownloaded;

    private void OthersUI()
    {
        OpenDataFolderUI();

        ImGui.SameLine();
        MultiCharaStatsUI();

        ImGui.SameLine();
        GraphWindowUI();

        ImGui.SameLine();
        HelpPageUI();

        ImGui.SameLine();
        LanguageSwitchUI();
        if (DalamudServices.Instance().PI.IsDev) TestingFeaturesUI();
    }

    // 打开数据文件夹 Open Data Folder
    private static void OpenDataFolderUI()
    {
        if (ImGuiComponents.IconButtonWithText(FontAwesomeIcon.Folder, Service.Lang.GetText("OpenDataFolder")))
            FileHelper.OpenDirectory(P.PlayerDataFolder);
        ImGuiOm.TooltipHover(Service.Lang.GetText("OpenDataFolder"));
    }

    // 图表窗口 Graphs Window
    private static void GraphWindowUI()
    {
        ImGui.BeginDisabled(SelectedCurrencyID == 0 || currentTransactions.Count <= 1);
        if (ImGuiComponents.IconButtonWithText(FontAwesomeIcon.ChartBar, Service.Lang.GetText("Graphs")))
            PluginWindowManager.Instance().Get<GraphWindow>().IsOpen ^= true;
        ImGuiOm.TooltipHover(Service.Lang.GetText("Graphs"));
        ImGui.EndDisabled();
    }

    // 帮助页面 Help Page
    private static void HelpPageUI()
    {
        if (ImGuiComponents.IconButtonWithText(FontAwesomeIcon.QuestionCircle, $"{Service.Lang.GetText("NeedHelp")}"))
            ImGui.OpenPopup("NeedHelp");
        ImGuiOm.TooltipHover(Service.Lang.GetText("NeedHelp"));

        if (ImGui.BeginPopup("NeedHelp"))
        {
            ImGui.PushStyleColor(ImGuiCol.Button, ImGuiColors.TankBlue);
            if (ImGui.Button(Service.Lang.GetText("OpenGitHubIssue")))
                Util.OpenLink("https://github.com/NexusFFXIV/CurrencyTrackerReborn/issues");
            ImGuiOm.TooltipHover(Service.Lang.GetText("OpenGitHubIssue"));
            ImGui.PopStyleColor();

            ImGui.SameLine();
            ImGui.PushStyleColor(ImGuiCol.Button, ImGuiColors.ParsedPurple);
            if (ImGui.Button(Service.Lang.GetText("OpenDiscordThread")))
                Util.OpenLink("https://discord.com/channels/581875019861328007/1019646133305344090/threads/1163039624957010021");
            ImGuiOm.TooltipHover(Service.Lang.GetText("OpenDiscordThread"));
            ImGui.PopStyleColor();

            ImGui.SameLine();
            if (ImGui.Button(Service.Lang.GetText("OpenQQChannel")))
                Util.OpenLink("https://pd.qq.com/s/fttirpnql");
            ImGuiOm.TooltipHover(Service.Lang.GetText("OpenQQChannel"));
            ImGui.EndPopup();
        }
    }

    // 界面语言切换功能 Language Switch
    private void LanguageSwitchUI()
    {
        if (ImGuiComponents.IconButtonWithText(FontAwesomeIcon.Globe, Service.Lang.GetText("Languages")))
            ImGui.OpenPopup("LanguagesList");
        ImGuiOm.TooltipHover(Service.Lang.GetText("Languages"));

        if (ImGui.BeginPopup("LanguagesList"))
        {
            ImGui.BeginGroup();

            for (var i = 0; i < LanguageManager.LanguageNames.Length; i++)
            {
                var languageInfo = LanguageManager.LanguageNames[i];
                if (ImGui.Selectable(languageInfo.DisplayName, PluginConfig.Instance().SelectedLanguage == languageInfo.Language))
                    Service.Lang.SwitchLanguage(languageInfo.Language);
                ImGuiOm.TooltipHover($"By: {string.Join(", ", languageInfo.Translators)}");

                if (i + 1 != LanguageManager.LanguageNames.Length) ImGui.Separator();
            }

            ImGui.EndGroup();

            ImGui.Separator();
            ImGui.Separator();

            if (ImGuiOm.ButtonIconSelectable
                (
                    "UpdateTranslations",
                    isLangDownloading
                        ? FontAwesomeIcon.Spinner
                        : FontAwesomeIcon.CloudDownloadAlt,
                    Service.Lang.GetText("UpdateTranslations"),
                    true
                ))
            {
                if (!isLangDownloading)
                {
                    isLangDownloading = true;
                    isLangDownloaded  = false;
                    Task.Run
                    (async () =>
                        {
                            await LanguageUpdater.DownloadLanguageFilesAsync();
                            isLangDownloading = false;
                            isLangDownloaded  = true;
                            Service.Lang.SwitchLanguage(PluginConfig.Instance().SelectedLanguage);
                        }
                    );
                }
            }

            ImGui.Separator();

            if (ImGuiOm.ButtonIconSelectable("HelpTranslate", FontAwesomeIcon.Language, Service.Lang.GetText("HelpTranslate"), true))
                Util.OpenLink("https://crowdin.com/project/currencytrackerreborn");

            ImGui.EndPopup();
        }
    }

    private static void TestingFeaturesUI() { }
}
