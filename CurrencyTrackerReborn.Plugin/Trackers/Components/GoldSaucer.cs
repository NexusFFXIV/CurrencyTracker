using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager.Tracker;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Utility;

namespace CurrencyTrackerReborn.Trackers.Components;

// 过时，需要重写 Outdated, Need Rewrite
public class GoldSaucer : TrackerComponentBase
{
    private bool isRewardPending;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.GoldSaucer;
    public override bool IsCapturePending => isRewardPending;

    protected override void OnInit()
    {
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PreSetup,    "GoldSaucerReward", GoldSaucerHandler);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup,   "GoldSaucerReward", GoldSaucerHandler);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, "GoldSaucerReward", GoldSaucerHandler);
    }

    private unsafe void GoldSaucerHandler(AddonEvent type, AddonArgs args)
    {
        switch (type)
        {
            case AddonEvent.PreSetup:
                isRewardPending = true;
                HandlerManager.ChatHandler.IsBlocked = true;
                break;
            case AddonEvent.PostSetup:
                var addon = args.Addon.ToStruct();
                if (!AtkAddonExtensions.IsAddonAndNodesReady(addon)) return;

                var textNode = addon->GetTextNodeById(5);
                if (textNode == null) return;

                var gameName = textNode->NodeText.StringPtr.ExtractText();
                TrackerManager.CheckCurrency(29, string.Empty, $"({gameName})", RecordChangeType.All, 23, priority: InventoryChangePriority);
                break;
            case AddonEvent.PreFinalize:
                isRewardPending = false;
                if (!DalamudServices.Instance().Condition[ConditionFlag.OccupiedInEvent]) HandlerManager.ChatHandler.IsBlocked = false;
                break;
        }
    }

    protected override void OnUninit()
    {
        isRewardPending = false;
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(GoldSaucerHandler);
    }
}
