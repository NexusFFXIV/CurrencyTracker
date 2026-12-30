using System.Collections.Generic;
using System.Linq;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Trackers.Handlers;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Plugin.Services;
using CurrencyTrackerReborn.Services;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace CurrencyTrackerReborn.Trackers.Components;

public unsafe class MobDrops : TrackerComponentBase
{
    private static readonly Dictionary<ulong, string> EnemiesList = []; // Game Object ID - Name

    private static bool IsOnCombat;

    private        InventoryHandler? inventoryHandler;
    private static TaskHelper?       TaskHelper;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.MobDrop;
    public override bool IsCapturePending => inventoryHandler != null || IsOnCombat;

    protected override void OnInit()
    {
        TaskHelper ??= new TaskHelper { TimeoutMS = 10_000 };

        DalamudServices.Instance().Condition.ConditionChange += OnConditionChange;
        DalamudServices.Instance().Framework.Update          += OnUpdate;
    }

    private void OnConditionChange(ConditionFlag flag, bool value)
    {
        if (flag != ConditionFlag.InCombat || DalamudServices.Instance().Condition[ConditionFlag.BoundByDuty]) return;

        if (value)
        {
            if (TaskHelper.IsBusy || inventoryHandler != null) return;

            HandlerManager.ChatHandler.IsBlocked =   true;
            inventoryHandler                     ??= new InventoryHandler();

            IsOnCombat = true;
            return;
        }

        TaskHelper.Abort();
        TaskHelper.DelayNext(5000);
        TaskHelper.Enqueue(EndMobDropsHandler);
    }

    private static void OnUpdate(IFramework framework)
    {
        if (!IsOnCombat) return;

        var currentTarget = TargetManager.Target;
        if (currentTarget == null) return;
        var targetName = currentTarget.Name.ToString();
        if (EnemiesList.ContainsKey(currentTarget.GameObjectId) || EnemiesList.ContainsValue(targetName)) return;
        if (currentTarget.ObjectKind != ObjectKind.BattleNpc) return;

        var gameObj = (GameObject*)currentTarget.Address;
        if (gameObj         == null) return;
        if (gameObj->FateId != 0) return;

        EnemiesList[currentTarget.GameObjectId] = targetName;
        DalamudServices.Instance().Log.Debug($"Added {targetName} to the mob list");
    }

    private bool? EndMobDropsHandler()
    {
        if (DalamudServices.Instance().Condition[ConditionFlag.InCombat]) return true;

        if (EnemiesList.Count > 0)
        {
            DalamudServices.Instance().Log.Debug("Combat Ends, Currency Change Check Starts.");
            var items = inventoryHandler?.Items ?? [];
            TrackerManager.CheckCurrencies
            (
                items,
                "",
                $"({Service.Lang.GetText("MobDrops-MobDropsNote", string.Join(", ", EnemiesList.Values.TakeLast(3)))})",
                RecordChangeType.All,
                8,
                priority: InventoryChangePriority
            );
        }

        EnemiesList.Clear();
        HandlerManager.ChatHandler.IsBlocked = false;
        HandlerManager.Nullify(ref inventoryHandler);
        IsOnCombat = false;
        DalamudServices.Instance().Log.Debug("Currency Change Check Completes.");

        return true;
    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().Condition.ConditionChange -= OnConditionChange;
        DalamudServices.Instance().Framework.Update          -= OnUpdate;
        IsOnCombat                                    =  false;
        EnemiesList.Clear();

        HandlerManager.Nullify(ref inventoryHandler);
        TaskHelper?.Abort();
        TaskHelper = null;
    }
}
