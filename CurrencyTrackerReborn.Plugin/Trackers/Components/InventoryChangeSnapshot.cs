using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Trackers;
using CurrencyTrackerReborn.Trackers.Handlers;
using Dalamud.Game.Inventory.InventoryEventArgTypes;
using Dalamud.Plugin.Services;

namespace CurrencyTrackerReborn.Trackers.Components;

public class InventoryChangeSnapshot : TrackerComponentBase
{
    private const double DebounceMilliseconds = 750;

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

        Interlocked.Exchange(ref lastInventoryChangeTimestamp, Stopwatch.GetTimestamp());
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        var latestChange = Interlocked.Read(ref lastInventoryChangeTimestamp);
        if (latestChange == 0 || latestChange == Interlocked.Read(ref processedInventoryChangeTimestamp)) return;
        if (Stopwatch.GetElapsedTime(latestChange).TotalMilliseconds < DebounceMilliseconds) return;

        Interlocked.Exchange(ref processedInventoryChangeTimestamp, latestChange);
        if (Interlocked.Read(ref lastInventoryChangeTimestamp) != latestChange) return;

        var services = DalamudServices.Instance();
        if (!services.ClientState.IsLoggedIn || P.CurrentCharacter == null) return;

        TrackerManager.CheckAllCurrencies(priority: InventoryChangePriority);
    }

    protected override void OnUninit()
    {
        var services = DalamudServices.Instance();
        services.GameInventory.InventoryChangedRaw -= OnInventoryChangedRaw;
        services.Framework.Update -= OnFrameworkUpdate;

        Interlocked.Exchange(ref lastInventoryChangeTimestamp, 0);
        Interlocked.Exchange(ref processedInventoryChangeTimestamp, 0);
    }
}
