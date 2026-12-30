using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Trackers.Handlers;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Utility;

namespace CurrencyTrackerReborn.Trackers.Components;

public unsafe class Trade : TrackerComponentBase
{
    private static InventoryHandler? InventoryHandler;
    private static TaskHelper?       TaskHelper;

    private static string TradeTargetName = string.Empty;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.Trade;
    public override bool IsCapturePending =>
        InventoryHandler != null ||
        !string.IsNullOrWhiteSpace(TradeTargetName) ||
        DalamudServices.Instance().Condition[ConditionFlag.TradeOpen];

    protected override void OnInit()
    {
        TaskHelper ??= new() { TimeoutMS = 15_000 };

        DalamudServices.Instance().Condition.ConditionChange += OnConditionChanged;
        if (DalamudServices.Instance().Condition[ConditionFlag.TradeOpen])
            OnConditionChanged(ConditionFlag.TradeOpen, true);
    }

    private void OnConditionChanged(ConditionFlag flag, bool value)
    {
        if (flag != ConditionFlag.TradeOpen) return;

        if (value)
        {
            TaskHelper.Enqueue(GetTradeTarget);
            TaskHelper.Enqueue(() => DalamudServices.Instance().Log.Debug($"Trade starts with {TradeTargetName}"));
        }
        else
        {
            if (string.IsNullOrWhiteSpace(TradeTargetName)) return;

            DalamudServices.Instance().Log.Debug($"Trade with {TradeTargetName} completed. Starts to check currency changes.");

            var items = InventoryHandler?.Items ?? [];

            TrackerManager.CheckCurrencies(items, string.Empty, $"({Service.Lang.GetText("TradeWith", TradeTargetName)})", RecordChangeType.All, 13, priority: InventoryChangePriority);

            HandlerManager.ChatHandler.IsBlocked = false;
            HandlerManager.Nullify(ref InventoryHandler);

            TradeTargetName = string.Empty;

            DalamudServices.Instance().Log.Debug("Currency changes check completes.");
        }
    }

    private bool GetTradeTarget()
    {
        if (!AtkAddonExtensions.IsAddonAndNodesReady(Addons.Trade)) return false;

        var textNode = Addons.Trade->GetTextNodeById(17);
        if (textNode == null) return false;

        TradeTargetName = textNode->NodeText.StringPtr.ExtractText();
        if (string.IsNullOrEmpty(TradeTargetName)) return false;

        HandlerManager.ChatHandler.IsBlocked =   true;
        InventoryHandler                     ??= new InventoryHandler();

        return true;

    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().Condition.ConditionChange -= OnConditionChanged;

        HandlerManager.Nullify(ref InventoryHandler);

        TaskHelper?.Abort();
        TaskHelper = null;

        TradeTargetName = string.Empty;
    }
}
