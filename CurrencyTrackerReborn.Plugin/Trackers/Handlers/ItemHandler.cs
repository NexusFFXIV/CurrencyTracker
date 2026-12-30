using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace CurrencyTrackerReborn.Trackers.Handlers;

public class ItemHandler : TrackerHandlerBase
{
    public const uint CurrencyItemUiCategoryId = 100;

    public static Dictionary<string, uint>? ItemNames   { get; set; }
    public static HashSet<uint>?            ItemIDs     { get; set; }
    public static HashSet<uint>?            CurrencyIDs { get; set; }

    protected override void OnInit()
    {
        var items = LuminaGetter.Get<Item>().ToArray();
        CurrencyIDs ??= [.. items.Where(x => x.ItemUICategory.RowId == CurrencyItemUiCategoryId).Select(x => x.RowId)];

        var selectableItems = items
            .Where
            (x => (x.ItemSortCategory.RowId != 5 && !x.IsUnique ||
                   x.ItemUICategory.RowId == CurrencyItemUiCategoryId) &&
                  !string.IsNullOrEmpty(x.Name.ToString())
            )
            .ToArray();
        var duplicateNames = selectableItems
            .GroupBy(x => x.Name.ToString(), StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.Ordinal);

        ItemNames ??= selectableItems.ToDictionary
        (
            x => duplicateNames.Contains(x.Name.ToString())
                     ? $"{x.Name.ToString()} [{x.RowId}]"
                     : x.Name.ToString(),
            x => x.RowId
        );
        ItemIDs ??= [.. items.Where(x => x.RowId != 0).Select(x => x.RowId)];
    }

    protected override void OnUninit() { }
}
