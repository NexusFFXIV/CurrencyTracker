using System.Collections.Generic;
using System.Threading;
using Dalamud.Game.Inventory.InventoryEventArgTypes;

namespace CurrencyTrackerReborn.Trackers.Handlers;

public class InventoryHandler : TrackerHandlerBase
{
    private static int activeCaptureCount;
    private bool isCaptureRegistered;

    public static bool HasActiveCapture => Volatile.Read(ref activeCaptureCount) > 0;

    public HashSet<uint> Items { get; set; } = [];

    public InventoryHandler() =>
        Init();

    protected override void OnInit()
    {
        DalamudServices.Instance().GameInventory.InventoryChangedRaw += OnInventoryChangedRaw;
        isCaptureRegistered = true;
        Interlocked.Increment(ref activeCaptureCount);
    }

    private void OnInventoryChangedRaw(IReadOnlyCollection<InventoryEventArgs> events)
    {
        foreach (var eventArgs in events)
        {
            Items.Add(eventArgs.Item.ItemId);
            if (DalamudServices.Instance().PI.IsDev) DalamudServices.Instance().Log.Debug(eventArgs.ToString());
        }
    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().GameInventory.InventoryChangedRaw -= OnInventoryChangedRaw;

        if (isCaptureRegistered)
        {
            isCaptureRegistered = false;
            Interlocked.Decrement(ref activeCaptureCount);
        }

        Items.Clear();
    }
}
