using CurrencyTrackerReborn.Windows;
using CurrencyTrackerReborn.Services;

namespace CurrencyTrackerReborn.Internal;

internal static class PluginWindow
{

    public static void Init()
    {
        var manager = PluginWindowManager.Instance();

        manager.AddWindow<Main>();
        manager.AddWindow<GraphWindow>();
        manager.AddWindow<Settings>();
        manager.AddWindow<CurrencySettings>();

        DalamudServices.Instance().UIBuilder.OpenMainUi   += ToggleMainWindow;
        DalamudServices.Instance().UIBuilder.OpenConfigUi += ToggleSettingsWindow;
    }
    
    public static void Uninit()
    {
        var manager = PluginWindowManager.Instance();
        
        manager.RemoveWindow<Main>();
        manager.RemoveWindow<GraphWindow>();
        manager.RemoveWindow<Settings>();
        manager.RemoveWindow<CurrencySettings>();
        
        DalamudServices.Instance().UIBuilder.OpenMainUi   -= ToggleMainWindow;
        DalamudServices.Instance().UIBuilder.OpenConfigUi -= ToggleSettingsWindow;
    }

    private static void ToggleMainWindow()
    {
        if (PluginWindowManager.Instance().Get<Main>() is not { } main)
            return;
        
        if (!GameState.IsLoggedIn)
            return;
        
        main.IsOpen ^= true;
    }
    
    private static void ToggleSettingsWindow()
    {
        if (PluginWindowManager.Instance().Get<Settings>() is not { } settings)
            return;
        
        if (!GameState.IsLoggedIn)
            return;
        
        settings.IsOpen ^= true;
    }
}
