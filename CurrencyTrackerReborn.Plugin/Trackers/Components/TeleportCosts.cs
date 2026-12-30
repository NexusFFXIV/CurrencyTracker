using System.Collections.Generic;
using System.Linq;
using CurrencyTrackerReborn.Internal;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Hooking;
using Dalamud.Utility.Signatures;
using Lumina.Excel.Sheets;

namespace CurrencyTrackerReborn.Trackers.Components;

public class TeleportCosts : TrackerComponentBase
{
    private delegate void ActorControlSelfDelegate
    (
        uint  category,
        uint  eventId,
        uint  param1,
        uint  param2,
        uint  param3,
        uint  param4,
        uint  param5,
        uint  param6,
        uint  param7,
        uint  param8,
        ulong targetId,
        byte  param9
    );

    [Signature("E8 ?? ?? ?? ?? 0F B7 0B 83 E9 64", DetourName = nameof(ActorControlSelfDetour))]
    private Hook<ActorControlSelfDelegate>? ActorControlSelfHook;

    private delegate byte TeleportActionSelfDelegate(long p1, uint p2, byte p3);

    [Signature("E8 ?? ?? ?? ?? 48 8B 4B 10 84 C0 48 8B 01 74 2C ?? ?? ?? ?? ?? ?? ?? ??", DetourName = nameof(TeleportActionSelfDetour))]
    private Hook<TeleportActionSelfDelegate>? TeleportActionSelfHook;

    private static          Dictionary<uint, string> AetheryteNames   = [];
    private static readonly uint[]                   TpCostCurrencies = [1, 7569];

    private static string tpDestination = string.Empty; // Aetheryte Name

    private static TaskHelper? TaskHelper;
    private bool isTeleportPending;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.TeleportCost;
    public override bool IsCapturePending => isTeleportPending;

    protected override void OnInit()
    {
        TaskHelper ??= new TaskHelper { TimeoutMS = 60000 };

        DalamudServices.Instance().Hook.InitializeFromAttributes(this);
        ActorControlSelfHook?.Enable();
        TeleportActionSelfHook?.Enable();

        AetheryteNames = LuminaGetter.Get<Aetheryte>()
                                     .Select
                                     (row => new
                                         {
                                             row.RowId,
                                             Name = DalamudServices.Instance().PI.Sanitizer.Sanitize
                                             (
                                                 row.PlaceName.ValueNullable?.Name.ToString()
                                             )
                                         }
                                     )
                                     .Where(x => !string.IsNullOrEmpty(x.Name))
                                     .ToDictionary(x => x.RowId, x => x.Name);
    }

    private byte TeleportActionSelfDetour(long p1, uint p2, byte p3)
    {
        if (!AetheryteNames.TryGetValue(p2, out tpDestination))
            DalamudServices.Instance().Log.Warning($"Unknown Aetheryte Name {p2}");

        return TeleportActionSelfHook.Original(p1, p2, p3);
    }

    private void ActorControlSelfDetour
    (
        uint  category,
        uint  eventId,
        uint  param1,
        uint  param2,
        uint  param3,
        uint  param4,
        uint  param5,
        uint  param6,
        uint  param7,
        uint  param8,
        ulong targetId,
        byte  param9
    )
    {
        ActorControlSelfHook.Original(category, eventId, param1, param2, param3, param4, param5, param6, param7, param8, targetId, param9);

        if (eventId == 517 && param1 is 4590 or 4591 && param2 != 0)
        {
            isTeleportPending = true;
            HandlerManager.ChatHandler.IsBlocked = true;
            TaskHelper.Enqueue(GetTeleportType);
        }
    }

    private bool? GetTeleportType()
    {
        switch (DalamudServices.Instance().Condition[ConditionFlag.BetweenAreas])
        {
            case true when DalamudServices.Instance().Condition[ConditionFlag.BetweenAreas51]:
                TaskHelper.Enqueue(() => GetTeleportResult(true));
                break;
            case true:
                TaskHelper.Enqueue(() => GetTeleportResult(false));
                break;
            default:
                isTeleportPending = false;
                HandlerManager.ChatHandler.IsBlocked = false;
                break;
        }

        return true;
    }

    private bool? GetTeleportResult(bool isBetweenArea)
    {
        if (IsStillOnTeleport()) return false;

        if (isBetweenArea)
        {
            TrackerManager.CheckCurrencies
            (
                TpCostCurrencies,
                PreviousLocationName,
                $"({Service.Lang.GetText("TeleportTo", PluginConfig.Instance().ComponentProp["RecordDesAetheryteName"] ? tpDestination : CurrentLocationName)})",
                priority: InventoryChangePriority
            );

        }
        else
        {
            TrackerManager.CheckCurrencies
            (
                TpCostCurrencies,
                PreviousLocationName,
                PluginConfig.Instance().ComponentProp["RecordDesAetheryteName"]
                    ? $"({Service.Lang.GetText("TeleportTo", tpDestination)})"
                    : $"{Service.Lang.GetText("TeleportWithinArea")}",
                priority: InventoryChangePriority
            );
        }

        tpDestination                        = string.Empty;
        HandlerManager.ChatHandler.IsBlocked = false;
        isTeleportPending                    = false;
        return true;
    }

    private static bool IsStillOnTeleport() =>
        DalamudServices.Instance().Condition[ConditionFlag.BetweenAreas] || DalamudServices.Instance().Condition[ConditionFlag.OccupiedInEvent];

    protected override void OnUninit()
    {
        isTeleportPending = false;
        ActorControlSelfHook?.Dispose();
        ActorControlSelfHook = null;

        TeleportActionSelfHook?.Dispose();
        TeleportActionSelfHook = null;

        TaskHelper?.Abort();
        TaskHelper = null;
    }
}
