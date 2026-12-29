using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using CurrencyTrackerReborn.Infos;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Services;

namespace CurrencyTrackerReborn.Windows;

public partial class CurrencySettings
{
    private static ConcurrentDictionary<TransactionFileCategoryInfo, long> CurrencyAmountInfoDic = new();

    private static void CurrencyAmountInfoUI()
    {
        if (Throttler.Shared.Throttle
                ("CurrencyAmountInfoUI", 1000))
            Main.CharacterCurrencyInfos.FirstOrDefault(x => x.Character.ContentID == LocalPlayerState.ContentID).SubCurrencyAmount.TryGetValue
                (Main.SelectedCurrencyID, out CurrencyAmountInfoDic);

        if (!CurrencyAmountInfoDic.IsEmpty)
        {
            if (ImGui.CollapsingHeader($"{Service.Lang.GetText("Amount")}"))
            {
                ImGui.BeginGroup();

                foreach (var source in CurrencyAmountInfoDic)
                {
                    if (source.Value == 0) continue;
                    ImGui.Text(source.Key.Category.GetSelectedViewName(source.Key.ID));
                }

                ImGui.EndGroup();

                ImGui.SameLine();
                ImGui.Spacing();

                ImGui.SameLine();
                ImGui.BeginGroup();

                foreach (var source in CurrencyAmountInfoDic)
                {
                    if (source.Value == 0) continue;
                    ImGui.Text(source.Value.ToString("N0"));
                }

                ImGui.EndGroup();
            }
        }
    }
}
