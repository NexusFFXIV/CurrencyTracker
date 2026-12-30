using System.Collections.Generic;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Internal;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Trackers.Handlers;
using FFXIVClientStructs.FFXIV.Client.Enums;
using CurrencyTrackerReborn.Services;

namespace CurrencyTrackerReborn.Trackers.Components;

public class DutyRewards : TrackerComponentBase
{
    private static readonly HashSet<TerritoryIntendedUse> ContentUseToIgnore =
    [
        TerritoryIntendedUse.Eureka,
        TerritoryIntendedUse.Bozja,
        TerritoryIntendedUse.CosmicExploration,
        TerritoryIntendedUse.OccultCrescent
    ];

    private InventoryHandler? InventoryHandler;

    private static bool   IsDutyStarted;
    private static string DutyName = string.Empty;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.DutyReward;
    public override bool IsCapturePending => InventoryHandler != null || IsDutyStarted;

    protected override void OnInit()
    {
        DalamudServices.Instance().ClientState.TerritoryChanged += OnZoneChange;
        OnZoneChange(0);
    }

    private void OnZoneChange(uint zone)
    {
        if (IsDutyStarted)
        {
            if (GameState.ContentFinderCondition > 0 && !ContentUseToIgnore.Contains(GameState.CurrentTerritoryIntendedUse))
                return;

            DalamudServices.Instance().Log.Debug($"Duty {DutyName} completed. Starts to check currency changes.");

            var items = InventoryHandler?.Items ?? [];
            TrackerManager.CheckCurrencies
            (
                items,
                PreviousLocationName,
                PluginConfig.Instance().ComponentProp["RecordContentName"]
                    ? $"({DutyName})"
                    : string.Empty,
                RecordChangeType.All,
                2,
                priority: InventoryChangePriority
            );

            IsDutyStarted = false;
            DutyName      = string.Empty;

            HandlerManager.ChatHandler.IsBlocked = false;
            HandlerManager.Nullify(ref InventoryHandler);

            DalamudServices.Instance().Log.Debug("Currency changes check completes.");
            return;
        }

        if (GameState.ContentFinderCondition == 0 || ContentUseToIgnore.Contains(GameState.CurrentTerritoryIntendedUse))
            return;

        IsDutyStarted = true;
        DutyName      = GameState.ContentFinderConditionData.Name.ExtractText();

        HandlerManager.ChatHandler.IsBlocked =   true;
        InventoryHandler                     ??= new InventoryHandler();

        DalamudServices.Instance().Log.Debug($"Duty {DutyName} starts, recording all inventory changes.");
    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().ClientState.TerritoryChanged -= OnZoneChange;

        HandlerManager.Nullify(ref InventoryHandler);

        IsDutyStarted = false;
        DutyName      = string.Empty;
    }
}
