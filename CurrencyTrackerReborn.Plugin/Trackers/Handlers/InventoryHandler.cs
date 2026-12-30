using System.Collections.Generic;
using Dalamud.Game.Inventory.InventoryEventArgTypes;

namespace CurrencyTrackerReborn.Trackers.Handlers;

public class InventoryHandler : TrackerHandlerBase
{
    public HashSet<uint> Items { get; set; } = [];

    public InventoryHandler() =>
        Init();

    protected override void OnInit()
        => DalamudServices.Instance().GameInventory.InventoryChangedRaw += OnInventoryChangedRaw;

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

        Items.Clear();
    }
}
