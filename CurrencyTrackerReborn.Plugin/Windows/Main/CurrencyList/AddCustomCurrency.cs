using System;
using System.Collections.Generic;
using System.Linq;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Internal;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Tracker;
using CurrencyTrackerReborn.Manager.Transactions;
using CurrencyTrackerReborn.Trackers;
using CurrencyTrackerReborn.Trackers.Handlers;
using CurrencyTrackerReborn.Utilities;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;

namespace CurrencyTrackerReborn.Windows;

public partial class Main
{
    private enum AddCurrencyListKind
    {
        UntrackedCurrencies,
        Items
    }

    private static Dictionary<string, uint>? _currencyDicACC;
    private static string                    _searchFilterACC = string.Empty;
    private static uint                      _currencyIDACC;
    private static int                       _currentPageACC;
    private static AddCurrencyListKind       _addCurrencyListKindACC = AddCurrencyListKind.UntrackedCurrencies;

    private static void AddCustomCurrencyUI(float buttonWidth)
    {
        if (ButtonIconSelectable("AddCurrency", buttonWidth, FontAwesomeIcon.Plus, Service.Lang.GetText("Add")))
        {
            ResetSearchForACC();
            ImGui.OpenPopup("AddCustomCurrency");
        }

        if (ImGui.BeginPopup("AddCustomCurrency", ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.TextColored(ImGuiColors.DalamudYellow, Service.Lang.GetText("AddCustomCurrency"));
            ImGuiOm.HelpMarker(Service.Lang.GetText("CustomCurrencyHelp"));

            ImGui.Separator();

            ImGui.BeginGroup();
            ImGui.AlignTextToFramePadding();
            ImGui.Text($"{Service.Lang.GetText("Now")}:");

            ImGui.SetNextItemWidth(210f);
            ImGui.SameLine();

            if (ImGui.BeginCombo
                (
                    "###AddCustomCurrency",
                    _currencyIDACC != 0 ? CurrencyInfo.GetLocalName(_currencyIDACC) : Service.Lang.GetText("PleaseSelect"),
                    ImGuiComboFlags.HeightLarge
                ))
            {
                if (ImGui.RadioButton(Service.Lang.GetText("AddCurrencyListCurrencies"), _addCurrencyListKindACC == AddCurrencyListKind.UntrackedCurrencies))
                {
                    _addCurrencyListKindACC = AddCurrencyListKind.UntrackedCurrencies;
                    ResetSearchForACC();
                }

                ImGui.SameLine();
                if (ImGui.RadioButton(Service.Lang.GetText("AddCurrencyListItems"), _addCurrencyListKindACC == AddCurrencyListKind.Items))
                {
                    _addCurrencyListKindACC = AddCurrencyListKind.Items;
                    ResetSearchForACC();
                }

                ImGui.SetNextItemWidth(150f * ImGuiHelpers.GlobalScale);
                if (ImGui.InputTextWithHint("##SearchFilterACC", Service.Lang.GetText("PleaseSearch"), ref _searchFilterACC, 100))
                    LoadSearchResultForACC();

                var itemCount = _currencyDicACC.Count;
                var pageCount = Math.Max(1, (itemCount + 9) / 10);
                _currentPageACC = Math.Clamp(_currentPageACC, 0, pageCount - 1);
                var startIndex = _currentPageACC * 10;
                var endIndex   = Math.Min(startIndex + 10, itemCount);

                ImGui.SameLine();
                ImGui.PushID("AddCustomCurrencyPagingComponent");
                UIHelper.PagingComponent
                (
                    () => _currentPageACC = 0,
                    () =>
                    {
                        if (_currentPageACC > 0) _currentPageACC--;
                    },
                    () =>
                    {
                        if (_currentPageACC < pageCount - 1) _currentPageACC++;
                    },
                    () => { _currentPageACC = pageCount - 1; }
                );
                ImGui.PopID();

                ImGui.Separator();

                var items = _currencyDicACC.Skip(startIndex).Take(endIndex - startIndex);

                foreach (var item in items)
                {
                    ImGui.BeginDisabled(PluginConfig.Instance().AllCurrencies.ContainsKey(item.Value));
                    if (ImGui.Selectable($"{item.Key} ({item.Value})", item.Value == _currencyIDACC))
                        _currencyIDACC = item.Value;
                    ImGui.EndDisabled();

                    if (ImGui.IsWindowAppearing() && _currencyIDACC == item.Value) ImGui.SetScrollHereY();
                }

                ImGui.EndCombo();
            }

            ImGui.EndGroup();

            ImGui.SameLine();

            if (ImGuiOm.ButtonIcon("AddCustomCurrency", FontAwesomeIcon.Plus, Service.Lang.GetText("Add"), true))
            {
                if (_currencyIDACC == 0)
                {
                    DalamudServices.Instance().Chat.PrintError(Service.Lang.GetText("TransactionsHelp1"));
                    return;
                }

                if (PluginConfig.Instance().AllCurrencies.Keys.Contains(_currencyIDACC))
                {
                    DalamudServices.Instance().Chat.PrintError(Service.Lang.GetText("CustomCurrencyHelp1"));
                    return;
                }

                PluginConfig.Instance().TryAddCustomCurrency(_currencyIDACC, CurrencyInfo.GetLocalName(_currencyIDACC));
                PluginConfig.Instance().Save();

                ReloadOrderedOptions();

                TrackerManager.CheckCurrency(_currencyIDACC, "", "", RecordChangeType.All, 1, priority: CurrencyChangePriority.UserAction);
                currentTransactions = ApplyFilters(TransactionsHandler.LoadAllTransactions(SelectedCurrencyID)).ToDisplayTransaction();

                ResetSearchForACC();

                ImGui.CloseCurrentPopup();
                ImGui.EndCombo();
            }

            ImGui.EndPopup();
        }
    }

    private static void LoadSearchResultForACC()
    {
        _currentPageACC = 0;
        var allCurrencies = PluginConfig.Instance().AllCurrencies;
        var currencyIds = ItemHandler.CurrencyIDs ?? [];
        IEnumerable<KeyValuePair<string, uint>> candidates = ItemHandler.ItemNames!.Where(item => _addCurrencyListKindACC switch
        {
            AddCurrencyListKind.UntrackedCurrencies => currencyIds.Contains(item.Value) && !allCurrencies.ContainsKey(item.Value),
            AddCurrencyListKind.Items                => !currencyIds.Contains(item.Value),
            _                                        => false
        }).OrderBy(item => item.Key, StringComparer.CurrentCultureIgnoreCase);

        if (!string.IsNullOrWhiteSpace(_searchFilterACC))
        {
            var searchTerms = new List<string> { _searchFilterACC.Trim() };
            if (searchTerms[0].Length > 4 && searchTerms[0].EndsWith('e'))
                searchTerms.Add(searchTerms[0][..^1]);

            candidates = candidates.Where(item =>
                searchTerms.Any(term => item.Key.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        _currencyDicACC = candidates.ToDictionary(item => item.Key, item => item.Value);
    }

    private static void ResetSearchForACC()
    {
        _searchFilterACC = string.Empty;
        _currencyIDACC = 0;
        _currentPageACC = 0;
        LoadSearchResultForACC();
    }
}
