using System.Collections.Generic;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager.Tracker;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace CurrencyTrackerReborn.Trackers.Components;

public class SaddleBag : TrackerComponentBase
{
    public static readonly InventoryType[] SaddleBagInventories =
    [
        InventoryType.SaddleBag1, InventoryType.SaddleBag2
    ];

    internal static Dictionary<uint, long> InventoryItemCount = [];
    private static  string                 windowTitle        = string.Empty;
    private static bool isSaddleBagOpen;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.SaddleBag;
    public override bool IsCapturePending => isSaddleBagOpen;

    protected override void OnInit()
    {
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup,   "InventoryBuddy", OnSaddleBag);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, "InventoryBuddy", OnSaddleBag);
    }

    private unsafe void OnSaddleBag(AddonEvent type, AddonArgs args)
    {
        switch (type)
        {
            case AddonEvent.PostSetup:
            {
                windowTitle                          =  AtkAddonExtensions.GetWindowTitle(args.Addon.ToStruct());
                isSaddleBagOpen = true;
                DalamudServices.Instance().Framework.Update += SaddleBagScanner;

                break;
            }
            case AddonEvent.PreFinalize:
            {
                DalamudServices.Instance().Framework.Update -= SaddleBagScanner;
                DalamudServices.Instance().Framework.Update -= SaddleBagScanner;

                TrackerManager.CheckCurrencies
                (
                    InventoryItemCount.Keys,
                    "",
                    "",
                    0,
                    21,
                    TransactionFileCategory.SaddleBag,
                    priority: InventoryChangePriority
                );
                TrackerManager.CheckCurrencies(InventoryItemCount.Keys, "", $"({windowTitle})", 0, 21, priority: InventoryChangePriority);

                InventoryItemCount.Clear();
                isSaddleBagOpen = false;

                break;
            }
        }
    }

    private static void SaddleBagScanner(IFramework framework) =>
        InventoryScanner(SaddleBagInventories, ref InventoryItemCount);

    protected override void OnUninit()
    {
        DalamudServices.Instance().Framework.Update -= SaddleBagScanner;
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(OnSaddleBag);

        windowTitle = string.Empty;
        InventoryItemCount.Clear();
        isSaddleBagOpen = false;
    }
}
