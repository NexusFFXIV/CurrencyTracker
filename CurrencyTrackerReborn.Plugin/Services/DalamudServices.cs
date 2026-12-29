using Dalamud.Plugin;
using Dalamud.IoC;
using Dalamud.Plugin.Services;

namespace CurrencyTrackerReborn.Services;

/// <summary>Plugin scoped access to Dalamud's injected services.</summary>
internal sealed class DalamudServices
{
    private static DalamudServices? instance;

    [PluginService] public IAddonEventManager AddonEvent { get; private set; } = null!;
    [PluginService] public IAddonLifecycle AddonLifecycle { get; private set; } = null!;
    [PluginService] public IChatGui Chat { get; private set; } = null!;
    [PluginService] public IClientState ClientState { get; private set; } = null!;
    [PluginService] public ICommandManager Command { get; private set; } = null!;
    [PluginService] public ICondition Condition { get; private set; } = null!;
    [PluginService] public IDtrBar DTRBar { get; private set; } = null!;
    [PluginService] public IFramework Framework { get; private set; } = null!;
    [PluginService] public IDataManager DataManager { get; private set; } = null!;
    [PluginService] public ITargetManager TargetManager { get; private set; } = null!;
    [PluginService] public IGameGui GameGui { get; private set; } = null!;
    [PluginService] public IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] public IDutyState DutyState { get; private set; } = null!;
    [PluginService] public IGameInventory GameInventory { get; private set; } = null!;
    [PluginService] public IGameInteropProvider Hook { get; private set; } = null!;
    [PluginService] public IPluginLog Log { get; private set; } = null!;
    [PluginService] public ITextureProvider Texture { get; private set; } = null!;
    [PluginService] public IUiBuilder UIBuilder { get; private set; } = null!;

    public IDalamudPluginInterface PI { get; private set; } = null!;
    public DirectoryInfo ConfigDirectory => new(PI.GetPluginConfigDirectory());
    public FileInfo AssemblyLocation => new(typeof(Plugin).Assembly.Location);
    public bool IsDev => System.Diagnostics.Debugger.IsAttached;
    public Dalamud.Game.Text.Sanitizer.ISanitizer Sanitizer { get; private set; } = null!;

    public DalamudServices()
    {
    }

    public static void Init(IDalamudPluginInterface pi)
    {
        var services = pi.Create<DalamudServices>() ?? throw new InvalidOperationException("Dalamud service injection failed.");
        services.PI = pi;
        services.Sanitizer = new Dalamud.Game.Text.Sanitizer.Sanitizer(services.ClientState.ClientLanguage);
        instance = services;
    }
    public static void Uninit() => instance = null;
    public static DalamudServices Instance() => instance ?? throw new InvalidOperationException("Dalamud services have not been initialized.");
}
