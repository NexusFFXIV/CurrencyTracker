using System.Collections.Generic;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Internal;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace CurrencyTrackerReborn.Trackers.Components;

public class Retainer : TrackerComponentBase
{
    public static readonly InventoryType[] RetainerInventories =
    [
        InventoryType.RetainerPage1, InventoryType.RetainerPage2, InventoryType.RetainerPage3,
        InventoryType.RetainerPage4,
        InventoryType.RetainerCrystals, InventoryType.RetainerPage5, InventoryType.RetainerPage6,
        InventoryType.RetainerPage7, InventoryType.RetainerMarket
    ];

    private                 bool   isOnRetainer;
    private                 ulong  currentRetainerID;
    private                 string retainerWindowName = string.Empty;
    private static readonly uint[] retainerCurrencies = [1, 21072]; // Gil and Venture

    internal static Dictionary<ulong, Dictionary<uint, long>> InventoryItemCount = []; // Retainer ID - Currency ID : Amount

    private static TaskHelper? TaskHelper;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.Retainer;
    public override bool IsCapturePending => isOnRetainer;

    protected override void OnInit()
    {
        TaskHelper ??= new TaskHelper { TimeoutMS = int.MaxValue };

        if (P.CurrentCharacter is { ContentID: var contentID } && !PluginConfig.Instance().CharacterRetainers.ContainsKey(contentID))
        {
            PluginConfig.Instance().CharacterRetainers.Add(P.CurrentCharacter.ContentID, []);
            PluginConfig.Instance().Save();
        }

        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup,   "RetainerList",  OnRetainerList);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup,   "RetainerGrid0", OnRetainerInventory);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, "RetainerGrid0", OnRetainerInventory);
    }

    private unsafe void OnRetainerList(AddonEvent type, AddonArgs args)
    {
        var inventoryManager = InventoryManager.Instance();
        var retainerManager  = RetainerManager.Instance();

        if (inventoryManager == null || retainerManager == null) return;

        for (var i = 0U; i < retainerManager->GetRetainerCount(); i++)
        {
            var retainer = retainerManager->GetRetainerBySortedIndex(i);
            if (retainer == null) break;

            var retainerID   = retainer->RetainerId;
            var retainerName = retainer->NameString;
            var retainerGil  = retainer->Gil;

            var characterRetainers = PluginConfig.Instance().CharacterRetainers[P.CurrentCharacter.ContentID];

            characterRetainers[retainerID] = retainerName;

            if (!InventoryItemCount.TryGetValue(retainerID, out var itemCount))
            {
                itemCount                      = [];
                InventoryItemCount[retainerID] = itemCount;
            }

            itemCount[1] = retainerGil;

            retainerWindowName = AtkAddonExtensions.GetWindowTitle(args.Addon.ToStruct());
            TrackerManager.CheckCurrencies
            (
                retainerCurrencies,
                CurrentLocationName,
                "",
                RecordChangeType.All,
                22,
                TransactionFileCategory.Retainer,
                retainerID,
                InventoryChangePriority
            );
            TrackerManager.CheckCurrencies
            (
                retainerCurrencies,
                CurrentLocationName,
                $"({retainerWindowName} {retainerName})",
                RecordChangeType.All,
                22,
                TransactionFileCategory.Inventory,
                retainerID,
                InventoryChangePriority
            );
        }

        PluginConfig.Instance().Save();

        if (!isOnRetainer)
        {
            isOnRetainer                         =  true;
            HandlerManager.ChatHandler.IsBlocked =  true;
            DalamudServices.Instance().Framework.Update += RetainerUIWatcher;
        }
    }

    private unsafe void OnRetainerInventory(AddonEvent type, AddonArgs args)
    {
        var retainerManager = RetainerManager.Instance();
        if (retainerManager == null) return;

        currentRetainerID = retainerManager->LastSelectedRetainerId;

        if (!InventoryItemCount.TryGetValue(currentRetainerID, out var value))
        {
            value                                 = [];
            InventoryItemCount[currentRetainerID] = value;
        }

        switch (type)
        {
            case AddonEvent.PostSetup:
                TaskHelper.Enqueue(RetainerInventoryScanner);
                break;
            case AddonEvent.PreFinalize:
                TaskHelper.Abort();

                var retainerName = retainerManager->GetActiveRetainer()->NameString;

                TrackerManager.CheckCurrencies
                (
                    value.Keys,
                    "",
                    "",
                    RecordChangeType.All,
                    24,
                    TransactionFileCategory.Retainer,
                    currentRetainerID,
                    InventoryChangePriority
                );
                TrackerManager.CheckCurrencies
                (
                    value.Keys,
                    "",
                    $"({retainerWindowName} {retainerName})",
                    RecordChangeType.All,
                    24,
                    TransactionFileCategory.Inventory,
                    currentRetainerID,
                    InventoryChangePriority
                );
                break;
        }
    }

    private bool? RetainerInventoryScanner()
    {
        var tempDict = InventoryItemCount[currentRetainerID];
        InventoryScanner(RetainerInventories, ref tempDict);
        InventoryItemCount[currentRetainerID] = tempDict;

        return false;
    }

    private void RetainerUIWatcher(IFramework framework)
    {
        if (!isOnRetainer)
        {
            DalamudServices.Instance().Framework.Update -= RetainerUIWatcher;
            HandlerManager.ChatHandler.IsBlocked =  false;
            return;
        }

        if (!DalamudServices.Instance().Condition[ConditionFlag.OccupiedSummoningBell])
        {
            DalamudServices.Instance().Framework.Update -= RetainerUIWatcher;
            isOnRetainer                         =  false;
            currentRetainerID                    =  0;
            InventoryItemCount.Clear();
            HandlerManager.ChatHandler.IsBlocked = false;
        }
    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(OnRetainerList);
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(OnRetainerInventory);

        isOnRetainer       = false;
        retainerWindowName = string.Empty;
        currentRetainerID  = 0;
        InventoryItemCount.Clear();

        DalamudServices.Instance().Framework.Update -= RetainerUIWatcher;

        TaskHelper?.Abort();
        TaskHelper = null;
    }
}
