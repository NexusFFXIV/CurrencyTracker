using System.Collections.Generic;
using System.Diagnostics;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Trackers;
using Dalamud.Game.Inventory.InventoryEventArgTypes;
using Dalamud.Plugin.Services;

namespace CurrencyTrackerReborn.Trackers.Components;

public class InventoryChangeSnapshot : TrackerComponentBase
{
    private const double DebounceMilliseconds = 750;

    private readonly object sync = new();
    private readonly HashSet<uint> changedItemIds = [];

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.GeneralInventory;

    private long lastInventoryChangeTimestamp;
    private long processedInventoryChangeTimestamp;

    protected override void OnInit()
    {
        var services = DalamudServices.Instance();
        services.GameInventory.InventoryChangedRaw += OnInventoryChangedRaw;
        services.Framework.Update += OnFrameworkUpdate;
    }

    private void OnInventoryChangedRaw(IReadOnlyCollection<InventoryEventArgs> events)
    {
        if (events.Count == 0) return;

        lock (sync)
        {
            foreach (var eventArgs in events)
                AddChangedItemIds(eventArgs);

            lastInventoryChangeTimestamp = Stopwatch.GetTimestamp();
        }
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        HashSet<uint> itemsToCheck;
        lock (sync)
        {
            var latestChange = lastInventoryChangeTimestamp;
            if (latestChange == 0 || latestChange == processedInventoryChangeTimestamp) return;
            if (Stopwatch.GetElapsedTime(latestChange).TotalMilliseconds < DebounceMilliseconds) return;

            processedInventoryChangeTimestamp = latestChange;
            itemsToCheck = [.. changedItemIds];
            changedItemIds.Clear();
        }

        var services = DalamudServices.Instance();
        if (!services.ClientState.IsLoggedIn || P.CurrentCharacter == null) return;

        TrackerManager.CheckCurrencies(itemsToCheck, priority: InventoryChangePriority);
    }

    private void AddChangedItemIds(InventoryEventArgs eventArgs)
    {
        AddItemId(eventArgs.Item.BaseItemId);

        if (eventArgs is InventoryItemChangedArgs changed)
            AddItemId(changed.OldItemState.BaseItemId);

        if (eventArgs is InventoryComplexEventArgs complex)
        {
            AddChangedItemIds(complex.SourceEvent);
            AddChangedItemIds(complex.TargetEvent);
        }
    }

    private void AddItemId(uint itemId)
    {
        if (itemId == 0) return;
        changedItemIds.Add(itemId);
    }

    protected override void OnUninit()
    {
        var services = DalamudServices.Instance();
        services.GameInventory.InventoryChangedRaw -= OnInventoryChangedRaw;
        services.Framework.Update -= OnFrameworkUpdate;

        lock (sync)
        {
            changedItemIds.Clear();
            lastInventoryChangeTimestamp = 0;
            processedInventoryChangeTimestamp = 0;
        }
    }
}
