using System.Collections.Generic;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Trackers.Handlers;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace CurrencyTrackerReborn.Trackers.Components;

public class SpecialExchange : TrackerComponentBase
{
    private static readonly Dictionary<string, uint> UI = new() // Addon Name - Window Node ID
    {
        { "GrandCompanySupplyList", 27 },
        { "WeeklyBingoResult", 99 },
        { "ReconstructionBox", 31 },
        { "SatisfactionSupply", 1 }
    };

    internal static bool   isOnExchange;
    private static  string windowName = string.Empty;

    private InventoryHandler? inventoryHandler;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.SpecialExchange;
    public override bool IsCapturePending => inventoryHandler != null || isOnExchange;

    protected override void OnInit() =>
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup, UI.Keys, BeginExchange);

    private unsafe void BeginExchange(AddonEvent type, AddonArgs args)
    {
        if (isOnExchange || Exchange.IsOnExchange) return;

        var addon = (AtkUnitBase*)args.Addon.Address;
        if (addon == null) return;

        HandlerManager.ChatHandler.IsBlocked = true;

        isOnExchange     =   true;
        windowName       =   args.AddonName == "SatisfactionSupply" ? addon->AtkValues[7].String.ExtractText() : AtkAddonExtensions.GetWindowTitle(args.Addon.ToStruct());
        inventoryHandler ??= new InventoryHandler();

        DalamudServices.Instance().Framework.Update += OnFrameworkUpdate;
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        if (DalamudServices.Instance().Condition[ConditionFlag.OccupiedInEvent]) return;

        if (!isOnExchange && !Exchange.IsOnExchange)
        {
            DalamudServices.Instance().Framework.Update -= OnFrameworkUpdate;
            return;
        }

        EndExchangeHandler();
    }

    private void EndExchangeHandler()
    {
        if (Exchange.IsOnExchange) return;
        DalamudServices.Instance().Framework.Update -= OnFrameworkUpdate;

        DalamudServices.Instance().Log.Debug("Exchange Completes, Currency Change Check Starts.");

        isOnExchange = false;

        var items = inventoryHandler?.Items ?? [];
        TrackerManager.CheckCurrencies(items, "", $"({windowName})", RecordChangeType.All, 10, priority: InventoryChangePriority);

        windowName                           = string.Empty;
        HandlerManager.ChatHandler.IsBlocked = false;
        HandlerManager.Nullify(ref inventoryHandler);

        DalamudServices.Instance().Log.Debug("Currency Change Check Completes.");
    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().Framework.Update -= OnFrameworkUpdate;
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(BeginExchange);
        HandlerManager.Nullify(ref inventoryHandler);

        isOnExchange = false;
        windowName   = string.Empty;
    }
}
