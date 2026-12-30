using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Internal;
using CurrencyTrackerReborn.Manager.Transactions;
using CurrencyTrackerReborn.Trackers;
using CurrencyTrackerReborn.Trackers.Components;
using CurrencyTrackerReborn.Trackers.Handlers;
using CurrencyTrackerReborn.Utilities;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Plugin.Services;
using IntervalUtility;

namespace CurrencyTrackerReborn.Manager.Tracker;

public class TrackerManager
{
    private const double CurrencyCheckDebounceMilliseconds = 750;

    private readonly record struct CurrencyCheckKey(uint CurrencyId, TransactionFileCategory Category, ulong Id);

    private sealed class PendingCurrencyCheck
    {
        public string LocationName { get; set; } = string.Empty;
        public string NoteContent { get; set; } = string.Empty;
        public RecordChangeType RecordChangeType { get; set; }
        public uint Source { get; set; }
        public CurrencyChangePriority Priority { get; set; }
        public long QueuedAt { get; set; }
    }

    private static readonly object PendingChecksLock = new();
    private static readonly Dictionary<CurrencyCheckKey, Dictionary<CurrencyChangePriority, PendingCurrencyCheck>> PendingChecks = [];

    public delegate void CurrencyChangedDelegate(uint currencyID, TransactionFileCategory category, ulong ID);

    public static event CurrencyChangedDelegate? CurrencyChanged;

    internal static void Init()
    {
        InitTracking();

        foreach (var currency in CurrencyInfo.PresetCurrencies)
        {
            if (!PluginConfig.Instance().PresetCurrencies.ContainsKey(currency))
            {
                var currencyName = CurrencyInfo.GetLocalName(currency);
                if (!string.IsNullOrEmpty(currencyName))
                    PluginConfig.Instance().TryAddPresetCurrency(currency, currencyName);
            }
        }

        PluginConfig.Instance().ReplacePresetCurrencies
        (
            PluginConfig.Instance().PresetCurrencies.Where(kv => CurrencyInfo.PresetCurrencies.Contains(kv.Key))
        );
        PluginConfig.Instance().Save();

        if (PluginConfig.Instance().FirstOpen)
        {
            foreach (var currencyID in CurrencyInfo.DefaultCustomCurrencies)
            {
                var currencyName = CurrencyInfo.GetLocalName(currencyID);

                if (string.IsNullOrEmpty(currencyName)) continue;

                PluginConfig.Instance().TryAddCustomCurrency(currencyID, currencyName);
            }

            PluginConfig.Instance().FirstOpen = false;
            PluginConfig.Instance().Save();
        }
    }

    internal static void InitTracking()
    {
        HandlerManager.Init();
        PluginConfig.Instance().ComponentEnabled.TryAdd(nameof(InventoryChangeSnapshot), true);
        DalamudServices.Instance().Framework.Update += ProcessPendingCurrencyChecks;
        ComponentManager.Init();

        CheckAllCurrencies(priority: CurrencyChangePriority.GeneralInventory);
        DalamudServices.Instance().Log.Debug("Currency Tracker Activated");
    }

    internal static bool CheckCurrency
    (
        uint                    currencyID,
        string                  locationName     = "",
        string                  noteContent      = "",
        RecordChangeType        recordChangeType = 0,
        uint                    source           = 0,
        TransactionFileCategory category         = 0,
        ulong                   ID               = 0,
        CurrencyChangePriority priority         = CurrencyChangePriority.ContextualTracker
    )
    {
        // Contextual inventory handlers can report every item observed in the
        // inventory snapshot. Only currencies explicitly enabled in the UI are
        // eligible for history tracking.
        if (!PluginConfig.Instance().AllCurrencies.ContainsKey(currencyID)) return false;

        return QueueCurrencyCheck
        (
            currencyID,
            locationName,
            noteContent,
            recordChangeType,
            source,
            category,
            ID,
            priority
        );
    }

    private static bool QueueCurrencyCheck
    (
        uint currencyID,
        string locationName,
        string noteContent,
        RecordChangeType recordChangeType,
        uint source,
        TransactionFileCategory category,
        ulong ID,
        CurrencyChangePriority priority
    )
    {
        var key = new CurrencyCheckKey(currencyID, category, ID);
        var queuedAt = Stopwatch.GetTimestamp();

        lock (PendingChecksLock)
        {
            if (!PendingChecks.TryGetValue(key, out var candidates))
                PendingChecks[key] = candidates = [];

            candidates[priority] = new PendingCurrencyCheck
            {
                LocationName = locationName,
                NoteContent = noteContent,
                RecordChangeType = recordChangeType,
                Source = source,
                Priority = priority,
                QueuedAt = queuedAt
            };
        }

        return true;
    }

    private static void ProcessPendingCurrencyChecks(IFramework framework)
    {
        if (!DalamudServices.Instance().ClientState.IsLoggedIn || P.CurrentCharacter == null)
        {
            lock (PendingChecksLock)
                PendingChecks.Clear();
            return;
        }

        var now = Stopwatch.GetTimestamp();
        List<(CurrencyCheckKey Key, PendingCurrencyCheck[] Candidates)> readyChecks = [];

        lock (PendingChecksLock)
        {
            foreach (var (key, candidatesByPriority) in PendingChecks.ToArray())
            {
                var highestPriority = candidatesByPriority.Keys.MaxBy(priority => (int)priority);
                if (ComponentManager.HasCaptureAtOrAbovePriority(highestPriority)) continue;

                var latestCandidateTimestamp = candidatesByPriority.Values.Max(candidate => candidate.QueuedAt);
                if (Stopwatch.GetElapsedTime(latestCandidateTimestamp, now).TotalMilliseconds < CurrencyCheckDebounceMilliseconds) continue;

                var orderedCandidates = candidatesByPriority.Values
                    .OrderByDescending(candidate => (int)candidate.Priority)
                    .ToArray();

                readyChecks.Add((key, orderedCandidates));
                PendingChecks.Remove(key);
            }
        }

        foreach (var (key, candidates) in readyChecks)
            ProcessCurrencyCheck(key, candidates);
    }

    private static void ProcessCurrencyCheck(CurrencyCheckKey key, IReadOnlyList<PendingCurrencyCheck> candidates)
    {
        // A currency may have been removed from the tracker list while its
        // debounced check was pending.
        if (!PluginConfig.Instance().AllCurrencies.ContainsKey(key.CurrencyId)) return;

        if (!CheckRuleAreaRestrictions(key.CurrencyId)) return;

        var currencyAmount = CurrencyInfo.GetCurrencyAmount(key.CurrencyId, key.Category, key.Id);
        var previousAmount = CurrencyInfo.GetCurrencyAmountFromFile(key.CurrencyId, P.CurrentCharacter!, key.Category, key.Id);
        if (previousAmount == null && currencyAmount <= 0) return;

        var currencyChange = currencyAmount - (previousAmount ?? 0);
        if (currencyChange == 0) return;

        var selectedCandidate = candidates.FirstOrDefault(candidate =>
            candidate.RecordChangeType == RecordChangeType.All ||
            candidate.RecordChangeType == RecordChangeType.Positive && currencyChange > 0 ||
            candidate.RecordChangeType == RecordChangeType.Negative && currencyChange < 0);
        if (selectedCandidate == null) return;

        var locationName = string.IsNullOrEmpty(selectedCandidate.LocationName)
            ? CurrentLocationName
            : selectedCandidate.LocationName;

        if (previousAmount != null)
        {
            TransactionsHandler.AppendTransaction
            (
                key.CurrencyId,
                DateTime.Now,
                currencyAmount,
                currencyChange,
                locationName,
                selectedCandidate.NoteContent,
                key.Category,
                key.Id
            );
        }
        else
        {
            TransactionsHandler.AddTransaction
            (
                key.CurrencyId,
                DateTime.Now,
                currencyAmount,
                currencyAmount,
                locationName,
                selectedCandidate.NoteContent,
                key.Category,
                key.Id
            );
        }

        var currencyName = CurrencyInfo.GetName(key.CurrencyId);
        CurrencyChanged?.Invoke(key.CurrencyId, key.Category, key.Id);
        PostCurrencyChangeCheck
        (
            currencyName,
            key.CurrencyId,
            currencyAmount,
            currencyChange,
            key.Category,
            key.Id,
            selectedCandidate.Source
        );
    }

    private static void PostCurrencyChangeCheck
    (
        string                  currencyName,
        uint                    currencyID,
        long                    currencyAmount,
        long                    currencyChange,
        TransactionFileCategory category,
        ulong                   ID,
        uint                    source
    )
    {
        DalamudServices.Instance().Log.Debug($"{currencyName}({currencyID}) Changed ({currencyChange:+#,##0;-#,##0;0}) in {category}");
        if (DalamudServices.Instance().PI.IsDev) DalamudServices.Instance().Log.Debug($"Source: {source}");
        CheckRuleAmountCap(currencyID, (int)currencyAmount, (int)currencyChange, category, ID);
    }

    private static bool CheckRuleAreaRestrictions(uint currencyID)
    {
        if (!ItemHandler.ItemIDs.Contains(currencyID)) return false;

        if (!PluginConfig.Instance().CurrencyRules.TryGetValue(currencyID, out var rule))
            return true;

        // 地点限制 Location Restrictions
        if (rule.RestrictedAreas is not { Count: > 0 } areas) return true;

        return !rule.RegionRulesMode && !areas.Contains(CurrentLocationID) ||
               rule.RegionRulesMode  && areas.Contains(CurrentLocationID);
    }

    internal static bool CheckRuleAmountCap
    (
        uint                    currencyID,
        int                     currencyAmount,
        int                     currencyChange,
        TransactionFileCategory category,
        ulong                   ID
    )
    {
        if (!PluginConfig.Instance().CurrencyRules.TryGetValue(currencyID, out var rule))
            return true;

        if (rule.AlertedAmountIntervals is not { Count: > 0 } || rule.AlertedChangeIntervals is not { Count: > 0 })
            return true;

        var util = new IntervalUtil();

        // 数量 Amount
        CheckIntervals
        (
            currencyID,
            CurrencyInterval.LoadIntervals(currencyID, 0, new TransactionFileCategoryInfo(category, ID)),
            currencyAmount,
            "Amount"
        );

        // 收支 Change
        CheckIntervals
        (
            currencyID,
            CurrencyInterval.LoadIntervals(currencyID, 1, new TransactionFileCategoryInfo(category, ID)),
            currencyChange,
            "Change"
        );

        return true;

        void CheckIntervals(uint id, List<Interval<int>> intervals, int value, string type)
        {
            foreach (var interval in intervals)
            {
                if (util.InRange(interval, value, true) && PluginConfig.Instance().AlertNotificationChat)
                {
                    var message = Service.Lang.GetSeString
                    (
                        "AlertIntervalMessage",
                        Service.Lang.GetText(type),
                        value.ToString("N0"),
                        SeString.CreateItemLink(id, false),
                        category.GetSelectedViewName(ID),
                        interval.ToIntervalString()
                    );
                    DalamudServices.Instance().Chat.PrintError(message);
                }
            }
        }
    }

    internal static bool CheckCurrencies
    (
        IEnumerable<uint>       currencies,
        string                  locationName     = "",
        string                  noteContent      = "",
        RecordChangeType        recordChangeType = RecordChangeType.All,
        uint                    source           = 0,
        TransactionFileCategory category         = 0,
        ulong                   id               = 0,
        CurrencyChangePriority priority         = CurrencyChangePriority.ContextualTracker
    )
    {
        var isChanged = false;

        foreach (var currency in PluginConfig.Instance().AllCurrencies.Keys)
        {
            if (CheckCurrency(currency, locationName, noteContent, recordChangeType, source, category, id, priority))
                isChanged = true;
        }

        var enumerable = currencies as uint[] ?? currencies.ToArray();
        if (enumerable.Length == 0) return false;

        foreach (var currency in enumerable)
        {
            if (CheckCurrency(currency, locationName, noteContent, recordChangeType, source, category, id, priority))
                isChanged = true;
        }


        return isChanged;
    }

    internal static bool CheckAllCurrencies
    (
        string                  locationName     = "",
        string                  noteContent      = "",
        RecordChangeType        recordChangeType = RecordChangeType.All,
        uint                    source           = 0,
        TransactionFileCategory category         = 0,
        ulong                   ID               = 0,
        CurrencyChangePriority priority         = CurrencyChangePriority.ContextualTracker
    )
    {
        var isChanged = false;

        foreach (var currency in PluginConfig.Instance().AllCurrencies.Keys)
        {
            if (CheckCurrency(currency, locationName, noteContent, recordChangeType, source, category, ID, priority))
                isChanged = true;
        }

        return isChanged;
    }

    internal static void TriggerCurrencyChangedEvent(uint currencyID, TransactionFileCategory category, ulong ID)
        => CurrencyChanged?.Invoke(currencyID, category, ID);

    internal static void Uninit()
    {
        HandlerManager.Uninit();
        ComponentManager.Uninit();

        DalamudServices.Instance().Framework.Update -= ProcessPendingCurrencyChecks;
        lock (PendingChecksLock)
            PendingChecks.Clear();

        DalamudServices.Instance().Log.Debug("Currency Tracker Deactivated");
    }

    internal static void Dispose() => Uninit();
}
