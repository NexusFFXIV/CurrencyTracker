using System.Collections.Generic;
using System.Linq;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Trackers.Handlers;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using CurrencyTrackerReborn.Services;

namespace CurrencyTrackerReborn.Trackers.Components;

public class Exchange : TrackerComponentBase
{
    private static readonly string[] NormalAddons =
    [
        "InclusionShop",
        "CollectablesShop",
        "FreeCompanyExchange",
        "FreeCompanyCreditShop",
        "ShopExchangeCurrency",
        "Shop",
        "ItemSearch",
        "ShopExchangeItem",
        "SkyIslandExchange",
        "TripleTriadCoinExchange",
        "FreeCompanyChest",
        "MJIDisposeShop",
        "GrandCompanyExchange",
        "ReconstructionBuyback",
        "ShopExchangeCoin"
    ];

    private static readonly HashSet<string> WindowAddons =
    [
        "Repair",
        "PvpReward",
        "Materialize",
        "ColorantEquipment",
        "MiragePrism",
        "HWDSupply"
    ];

    private         string currentTargetName = string.Empty;
    internal static bool   IsOnExchange;
    private         string windowName = string.Empty;

    private InventoryHandler? inventoryHandler;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.Exchange;
    public override bool IsCapturePending => inventoryHandler != null || IsOnExchange;

    protected override void OnInit()
    {
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup,   NormalAddons.Concat(WindowAddons), BeginExchange);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, NormalAddons.Concat(WindowAddons), EndExchange);
    }

    private unsafe void BeginExchange(AddonEvent type, AddonArgs? args)
    {
        if (IsOnExchange || SpecialExchange.isOnExchange) return;

        var addon = args.Addon.ToStruct();
        if (args != null && addon != null && WindowAddons.TryGetValue(args.AddonName, out _))
            windowName = AtkAddonExtensions.GetWindowTitle(addon, nodeIDs: args.AddonName == "PvpReward" ? (4, 5) : null);
        else
            currentTargetName = TargetManager.Target?.Name.TextValue ?? string.Empty;

        IsOnExchange                         =   true;
        inventoryHandler                     ??= new InventoryHandler();
        HandlerManager.ChatHandler.IsBlocked =   true;
    }

    private void EndExchange(AddonEvent type, AddonArgs args)
    {
        if (SpecialExchange.isOnExchange) return;

        DalamudServices.Instance().Log.Debug("Exchange Completes, Currency Change Check Starts.");

        var items = inventoryHandler?.Items ?? [];
        TrackerManager.CheckCurrencies
        (
            items,
            string.Empty,
            $"({(WindowAddons.Contains(args.AddonName) ? windowName : Service.Lang.GetText("ExchangeWith", currentTargetName))})",
            RecordChangeType.All,
            3,
            priority: InventoryChangePriority
        );

        windowName                           = currentTargetName = string.Empty;
        HandlerManager.ChatHandler.IsBlocked = IsOnExchange      = false;
        HandlerManager.Nullify(ref inventoryHandler);

        DalamudServices.Instance().Log.Debug("Currency Change Check Completes.");
    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(BeginExchange);
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(EndExchange);
        HandlerManager.Nullify(ref inventoryHandler);
        IsOnExchange = false;
        currentTargetName = windowName = string.Empty;
    }
}
