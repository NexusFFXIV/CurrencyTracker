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
            AddItemIds(eventArgs);
            if (DalamudServices.Instance().PI.IsDev) DalamudServices.Instance().Log.Debug(eventArgs.ToString());
        }
    }

    private void AddItemIds(InventoryEventArgs eventArgs)
    {
        if (eventArgs.Item.BaseItemId != 0) Items.Add(eventArgs.Item.BaseItemId);

        if (eventArgs is InventoryItemChangedArgs changed && changed.OldItemState.BaseItemId != 0)
            Items.Add(changed.OldItemState.BaseItemId);

        if (eventArgs is InventoryComplexEventArgs complex)
        {
            AddItemIds(complex.SourceEvent);
            AddItemIds(complex.TargetEvent);
        }
    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().GameInventory.InventoryChangedRaw -= OnInventoryChangedRaw;

        Items.Clear();
    }
}
