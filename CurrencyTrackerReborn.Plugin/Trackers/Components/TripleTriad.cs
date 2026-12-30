using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Trackers.Handlers;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Utility;

namespace CurrencyTrackerReborn.Trackers.Components;

public class TripleTriad : TrackerComponentBase
{
    private bool              isTTOn;
    private string            ttRivalName  = string.Empty;
    private string            ttResultText = string.Empty;
    private InventoryHandler? inventoryHandler;

    public override CurrencyChangePriority InventoryChangePriority => CurrencyChangePriority.TripleTriad;
    public override bool IsCapturePending => inventoryHandler != null || isTTOn;

    protected override void OnInit()
    {
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup, "TripleTriad",       StartTripleTriad);
        DalamudServices.Instance().AddonLifecycle.RegisterListener(AddonEvent.PostSetup, "TripleTriadResult", EndTripleTriad);
    }

    private unsafe void StartTripleTriad(AddonEvent type, AddonArgs args)
    {
        isTTOn                               = true;
        HandlerManager.ChatHandler.IsBlocked = true;

        var addon = Addons.TripleTriad;
        if (addon != null)
            ttRivalName = addon->GetTextNodeById(187)->NodeText.StringPtr.ExtractText();

        inventoryHandler ??= new InventoryHandler();

        DalamudServices.Instance().Log.Debug("Triple Triad Starts");
    }

    private unsafe void EndTripleTriad(AddonEvent type, AddonArgs args)
    {
        if (!isTTOn) return;

        isTTOn = false;

        var addon = TripleTriadResult;

        if (addon != null)
        {
            var draw = addon->GetTextNodeById(5)->AtkResNode.IsVisible();
            var lose = addon->GetTextNodeById(4)->AtkResNode.IsVisible();
            var win  = addon->GetTextNodeById(3)->AtkResNode.IsVisible();

            ttResultText = draw ? Service.Lang.GetText("TripleTriad-Draw") :
                           lose ? Service.Lang.GetText("TripleTriad-Loss") :
                           win  ? Service.Lang.GetText("TripleTriad-Win") : string.Empty;
        }

        DalamudServices.Instance().Log.Debug("Triple Triad Match Ends, Currency Change Check Starts.");

        var items = inventoryHandler?.Items ?? [];
        TrackerManager.CheckCurrencies
        (
            items,
            "",
            $"({Service.Lang.GetText("TripleTriadWith", ttResultText, ttRivalName)})",
            RecordChangeType.All,
            14,
            priority: InventoryChangePriority
        );

        ttRivalName = ttResultText = string.Empty;
        HandlerManager.Nullify(ref inventoryHandler);

        DalamudServices.Instance().Log.Debug("Currency Change Check Completes.");
    }

    protected override void OnUninit()
    {
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(StartTripleTriad);
        DalamudServices.Instance().AddonLifecycle.UnregisterListener(EndTripleTriad);
        HandlerManager.Nullify(ref inventoryHandler);

        isTTOn      = false;
        ttRivalName = ttResultText = string.Empty;
    }
}
