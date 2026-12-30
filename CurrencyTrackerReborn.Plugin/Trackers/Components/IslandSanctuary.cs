using System.Collections.Generic;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Trackers.Handlers;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using CurrencyTrackerReborn.Services;

namespace CurrencyTrackerReborn.Trackers.Components;

public class IslandSanctuary : TrackerComponentBase
{
    private static readonly Dictionary<string, string> MJIModules = new()
    {
        { "MJIFarmManagement", Service.Lang.GetText("IslandFarm") },
        { "MJIAnimalManagement", Service.Lang.GetText("IslandPasture") }
    };

    private static readonly Dictionary<string, uint> MJIWindowModules = new()
    {
        { "MJIGatheringHouse", 75 },
        { "MJIRecipeNoteBook", 37 },
        { "MJIBuilding", 25 }
    };

    private bool   isOnWorkshop;
    private string windowTitle = string.Empty;

    private InventoryHandler? inventoryHandler;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.IslandSanctuary;
    public override bool IsCapturePending => inventoryHandler != null || isOnWorkshop;

    protected override void OnInit()
    {
        if (CurrentLocationID == 1055)
            OnZoneChanged(1055);

        DalamudServices.Instance().ClientState.TerritoryChanged += OnZoneChanged;

        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup,   MJIWindowModules.Keys, BeginMJIWindow);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, MJIWindowModules.Keys, EndMJIWindow);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup,   MJIModules.Keys,       BeginMJI);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, MJIModules.Keys,       EndMJI);
    }

    private void OnZoneChanged(uint zone)
    {
        if (zone == 1055)
            DalamudServices.Instance().Framework.Update += OnUpdate;
        else
            DalamudServices.Instance().Framework.Update -= OnUpdate;
    }

    private void OnUpdate(IFramework framework)
    {
        if (!Throttler.Shared.Throttle("IslandSanctuary-CheckWorkshop")) return;
        var currentTarget = TargetManager.Target;
        var prevTarget    = TargetManager.PreviousTarget;

        if (currentTarget?.BaseId == 1043078)
        {
            if (!isOnWorkshop)
            {
                isOnWorkshop                         =   true;
                inventoryHandler                     ??= new InventoryHandler();
                HandlerManager.ChatHandler.IsBlocked =   true;
            }
        }
        else if (prevTarget?.BaseId == 1043078 && isOnWorkshop)
        {
            if (currentTarget?.BaseId != prevTarget.BaseId)
            {
                isOnWorkshop = false;

                var items = inventoryHandler?.Items ?? [];
                TrackerManager.CheckCurrencies
                (
                    items,
                    string.Empty,
                    $"({Service.Lang.GetText("IslandWorkshop")})",
                    RecordChangeType.All,
                    7,
                    priority: InventoryChangePriority
                );

                HandlerManager.Nullify(ref inventoryHandler);
                HandlerManager.ChatHandler.IsBlocked = false;
            }
        }
    }

    private void BeginMJI(AddonEvent type, AddonArgs args)
    {
        inventoryHandler                     ??= new InventoryHandler();
        HandlerManager.ChatHandler.IsBlocked =   true;
    }

    private void EndMJI(AddonEvent type, AddonArgs args)
    {
        if (DalamudServices.Instance().Condition[ConditionFlag.OccupiedInEvent]) return;

        var items = inventoryHandler?.Items ?? [];
        TrackerManager.CheckCurrencies(items, "", $"({MJIModules[args.AddonName]})", RecordChangeType.All, 5, priority: InventoryChangePriority);

        HandlerManager.ChatHandler.IsBlocked = false;
        HandlerManager.Nullify(ref inventoryHandler);
    }

    private unsafe void BeginMJIWindow(AddonEvent type, AddonArgs args)
    {
        windowTitle                          =   AtkAddonExtensions.GetWindowTitle(args.Addon.ToStruct());
        inventoryHandler                     ??= new InventoryHandler();
        HandlerManager.ChatHandler.IsBlocked =   true;
    }

    private void EndMJIWindow(AddonEvent type, AddonArgs args)
    {
        if (DalamudServices.Instance().Condition[ConditionFlag.OccupiedInEvent]) return;

        var items = inventoryHandler?.Items ?? [];
        TrackerManager.CheckCurrencies(items, "", $"({windowTitle})", RecordChangeType.All, 6, priority: InventoryChangePriority);

        HandlerManager.ChatHandler.IsBlocked = false;
        HandlerManager.Nullify(ref inventoryHandler);
    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().Framework.Update             -= OnUpdate;
        DalamudServices.Instance().ClientState.TerritoryChanged -= OnZoneChanged;

        DalamudServices.Instance().AddonLifecycle.UnregisterListener(BeginMJIWindow, EndMJIWindow, EndMJI);

        HandlerManager.Nullify(ref inventoryHandler);

        isOnWorkshop = false;
        windowTitle  = string.Empty;
    }
}
