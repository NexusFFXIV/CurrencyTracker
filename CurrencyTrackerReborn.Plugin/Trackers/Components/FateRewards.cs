using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Utility;

namespace CurrencyTrackerReborn.Trackers.Components;

// 过时，需要重写 Outdated, Need Rewrite
public class FateRewards : TrackerComponentBase
{
    private bool isFateRewardPending;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.FateReward;
    public override bool IsCapturePending => isFateRewardPending;

    protected override void OnInit()
    {
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PreSetup,    "FateReward", FateHandler);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup,   "FateReward", FateHandler);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, "FateReward", FateHandler);
    }

    private unsafe void FateHandler(AddonEvent type, AddonArgs args)
    {
        switch (type)
        {
            case AddonEvent.PreSetup:
                isFateRewardPending = true;
                HandlerManager.ChatHandler.IsBlocked = true;
                break;
            case AddonEvent.PostSetup:
                var addon = args.Addon.ToStruct();
                if (!AtkAddonExtensions.IsAddonAndNodesReady(addon)) return;

                var textNode = addon->GetTextNodeById(6);
                if (textNode == null) return;

                var fateName = textNode->NodeText.StringPtr.ExtractText();
                TrackerManager.CheckAllCurrencies
                (
                    "",
                    $"({Service.Lang.GetText("Fate", fateName)})",
                    RecordChangeType.All,
                    23,
                    priority: InventoryChangePriority
                );
                break;
            case AddonEvent.PreFinalize:
                isFateRewardPending = false;
                if (!DalamudServices.Instance().Condition[ConditionFlag.OccupiedInEvent])
                    HandlerManager.ChatHandler.IsBlocked = false;
                break;
        }
    }

    protected override void OnUninit()
    {
        isFateRewardPending = false;
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(FateHandler);
    }
}
