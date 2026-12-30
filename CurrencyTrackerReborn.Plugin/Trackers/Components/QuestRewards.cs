using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Trackers.Handlers;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace CurrencyTrackerReborn.Trackers.Components;

public class QuestRewards : TrackerComponentBase
{
    private        InventoryHandler? inventoryHandler;
    private static TaskHelper?       TaskHelper;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.QuestReward;
    public override bool IsCapturePending => inventoryHandler != null;

    protected override void OnInit()
    {
        TaskHelper ??= new TaskHelper { TimeoutMS = int.MaxValue };

        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup,   "JournalResult", OnQuestRewards);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, "JournalResult", OnQuestRewards);
    }

    private unsafe void OnQuestRewards(AddonEvent type, AddonArgs? args)
    {
        var addon = (AtkUnitBase*)args.Addon.Address;
        if (addon == null) return;

        switch (type)
        {
            case AddonEvent.PostSetup:
                inventoryHandler                     ??= new InventoryHandler();
                HandlerManager.ChatHandler.IsBlocked =   true;
                break;
            case AddonEvent.PreFinalize:
                var atkValue  = addon->AtkValues[1];
                var questName = atkValue.Type == 0 ? string.Empty : atkValue.String.ExtractText();
                DalamudServices.Instance().Log.Debug($"Quest {questName} Ready to Finish!");

                TaskHelper.Enqueue(() => CheckQuestRewards(questName));
                break;
        }
    }

    private bool? CheckQuestRewards(string questName)
    {
        if (DalamudServices.Instance().Condition[ConditionFlag.OccupiedInEvent] || DalamudServices.Instance().Condition[ConditionFlag.BetweenAreas]) return false;

        DalamudServices.Instance().Log.Debug($"Quest {questName} Finished, Currency Change Check Starts.");
        var items = inventoryHandler?.Items ?? [];
        TrackerManager.CheckCurrencies
        (
            items,
            string.Empty,
            $"({Service.Lang.GetText("Quest", questName)})",
            RecordChangeType.All,
            9,
            priority: InventoryChangePriority
        );
        DalamudServices.Instance().Log.Debug("Currency Change Check Completes.");

        HandlerManager.ChatHandler.IsBlocked = false;
        HandlerManager.Nullify(ref inventoryHandler);
        return true;
    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(OnQuestRewards);
        HandlerManager.Nullify(ref inventoryHandler);

        TaskHelper?.Abort();
        TaskHelper = null;
    }
}
