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
    private bool isPremiumSaddleBagOpen;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.PremiumSaddleBag;
    public override bool IsCapturePending => isPremiumSaddleBagOpen;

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
                isPremiumSaddleBagOpen = true;
                TaskHelper.Enqueue(PSaddleBagScanner);

                break;
            case AddonEvent.PreFinalize:
                TaskHelper.Abort();

                TrackerManager.CheckCurrencies(InventoryItemCount.Keys, string.Empty, string.Empty,       0, 21, TransactionFileCategory.SaddleBag, priority: InventoryChangePriority);
                TrackerManager.CheckCurrencies(InventoryItemCount.Keys, string.Empty, $"({windowTitle})", 0, 21, priority: InventoryChangePriority);

                InventoryItemCount.Clear();
                isPremiumSaddleBagOpen = false;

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
        isPremiumSaddleBagOpen = false;

        TaskHelper?.Abort();
        TaskHelper = null;
    }
}
