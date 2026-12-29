using System.Collections.Generic;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager.Tracker;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace CurrencyTrackerReborn.Trackers.Components;

public class PremiumSaddleBag : TrackerComponentBase
{
    public static readonly InventoryType[] PSaddleBagInventories =
    [
        InventoryType.PremiumSaddleBag1, InventoryType.PremiumSaddleBag1
    ];

    internal static Dictionary<uint, long> InventoryItemCount = [];
    private         string                 windowTitle        = string.Empty;

    private static TaskHelper? TaskHelper;

    protected override void OnInit()
    {
        TaskHelper ??= new TaskHelper { TimeoutMS = int.MaxValue };

        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup,   "InventoryBuddy", OnPremiumSaddleBag);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, "InventoryBuddy", OnPremiumSaddleBag);
    }

    private unsafe void OnPremiumSaddleBag(AddonEvent type, AddonArgs args)
    {
        switch (type)
        {
            case AddonEvent.PostSetup:
                windowTitle = AtkAddonExtensions.GetWindowTitle(args.Addon.ToStruct());
                TaskHelper.Enqueue(PSaddleBagScanner);

                break;
            case AddonEvent.PreFinalize:
                TaskHelper.Abort();

                TrackerManager.CheckCurrencies(InventoryItemCount.Keys, string.Empty, string.Empty,       0, 21, TransactionFileCategory.SaddleBag);
                TrackerManager.CheckCurrencies(InventoryItemCount.Keys, string.Empty, $"({windowTitle})", 0, 21);

                InventoryItemCount.Clear();

                break;
        }
    }

    private static bool? PSaddleBagScanner()
    {
        InventoryScanner(PSaddleBagInventories, ref InventoryItemCount);

        return false;
    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(OnPremiumSaddleBag);

        windowTitle = string.Empty;
        InventoryItemCount.Clear();

        TaskHelper?.Abort();
        TaskHelper = null;
    }
}
