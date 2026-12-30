using System.Linq;
using System.Reflection;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Internal;
using CurrencyTrackerReborn.Manager.Tracker;
using Dalamud.Plugin;
using CurrencyTrackerReborn.Services;
using LanguageManager = CurrencyTrackerReborn.Manager.Langs.LanguageManager;

namespace CurrencyTrackerReborn.Manager;

public class Service
{
    public static void Init(IDalamudPluginInterface pi)
    {
        DalamudServices.Init(pi);

        var assembly = typeof(Plugin).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                      ?? assembly.GetName().Version?.ToString(4)
                      ?? "unknown";
        DalamudServices.Instance().Log.Information($"CurrencyTrackerReborn starting. Version={version}");

        InitLanguage();
        InitCharacter();

        TrackerManager.Init();
        CurrencyInfo.Init();
        
        PluginWindow.Init();
        PluginCommand.Init();
    }

    public static void Uninit()
    {
        PluginCommand.Uninit();
        PluginWindow.Uninit();
        
        TrackerManager.Dispose();
        CurrencyInfo.Uninit();
        
        DalamudServices.Uninit();
    }

    private static void InitLanguage()
    {
        var playerLang = PluginConfig.Instance().SelectedLanguage;

        if (string.IsNullOrEmpty(playerLang))
        {
            playerLang = DalamudServices.Instance().ClientState.ClientLanguage.ToString();
            if (LanguageManager.LanguageNames.All(x => x.Language != playerLang))
                playerLang = "English";

            PluginConfig.Instance().SelectedLanguage = playerLang;
            PluginConfig.Instance().Save();
        }

        Lang = new(playerLang);
    }

    private static void InitCharacter()
    {
        if (LocalPlayerState.ContentID == 0)
            return;

        P.CurrentCharacter = P.GetCurrentCharacter();
    }

    public static LanguageManager Lang   { get; set; } = null!;
}
