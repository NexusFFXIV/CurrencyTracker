using System.Text;
using CurrencyTrackerReborn.Manager;
using CurrencyTrackerReborn.Manager.Transactions;
using CurrencyTrackerReborn.Utilities;
using CurrencyTrackerReborn.Windows;
using CurrencyTrackerReborn.Services;
using Dalamud.Game.Command;
using TinyPinyin;

namespace CurrencyTrackerReborn.Internal;

internal class PluginCommand
{
    private const string MAIN_COMMAND = "/ct";
    
    public static void Init()
    {
        DalamudServices.Instance().Command.AddHandler(MAIN_COMMAND, new CommandInfo(OnMainCommand)
        {
            HelpMessage = $"{Service.Lang.GetText("CommandHelp")}\n{Service.Lang.GetText("CommandHelp1")}"
        });
    }

    public static void Uninit()
    {
        DalamudServices.Instance().Command.RemoveHandler(MAIN_COMMAND);
    }
    
    private static void OnMainCommand(string command, string args)
    {
        var mainWindow = PluginWindowManager.Instance().Get<Main>();
        
        if (string.IsNullOrEmpty(args))
        {
            mainWindow.IsOpen ^= true;
            return;
        }

        var matchingCurrencies = FindMatchingCurrencies(PluginConfig.Instance().AllCurrencies.Values.ToList(), args);
        var matchCount         = matchingCurrencies.Count;

        switch (matchCount)
        {
            case 0:
                DalamudServices.Instance().Chat.PrintError(Service.Lang.GetText("CommandHelp3"));
                break;
            case 1:
                var currencyName = matchingCurrencies[0];
                var currencyPair = PluginConfig.Instance().AllCurrencies.FirstOrDefault(x => x.Value == currencyName);
                var currencyID   = currencyPair.Key;

                if (!mainWindow.IsOpen || currencyID != Main.SelectedCurrencyID)
                {
                    mainWindow.IsOpen              = true;
                    Main.SelectedCurrencyID  = currencyID;
                    Main.currentTransactions = Main.ApplyFilters(TransactionsHandler.LoadAllTransactions(currencyID)).ToDisplayTransaction();
                }
                else
                    mainWindow.IsOpen = false;

                break;
            default:
                DalamudServices.Instance().Chat.PrintError($"{Service.Lang.GetText("CommandHelp2")}:");
                foreach (var currency in matchingCurrencies) DalamudServices.Instance().Chat.PrintError(currency);
                break;
        }

        return;

        static List<string> FindMatchingCurrencies(IReadOnlyCollection<string> currencyList, string partialName)
        {
            partialName = partialName.Normalize(NormalizationForm.FormKC);
            var isSimplified = PluginConfig.Instance().SelectedLanguage == "ChineseSimplified";

            var exactMatch = currencyList.FirstOrDefault(currency => string.Equals(currency, partialName, StringComparison.OrdinalIgnoreCase));
            if (exactMatch != null) return [exactMatch];

            return currencyList
                   .Where(currency => IsMatch(currency.Normalize(NormalizationForm.FormKC)))
                   .ToList();

            bool IsMatch(string normalizedCurrency)
            {
                return normalizedCurrency.Contains(partialName, StringComparison.OrdinalIgnoreCase) ||
                       isSimplified && PinyinHelper.GetPinyin(normalizedCurrency, "").Contains(partialName, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
