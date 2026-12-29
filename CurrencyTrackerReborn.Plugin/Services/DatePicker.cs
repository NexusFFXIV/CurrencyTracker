namespace CurrencyTrackerReborn.Services;

/// <summary>Compact date editor implemented with Dalamud's bundled ImGui bindings.</summary>
internal sealed class DatePicker
{
    public bool Draw(string label, ref DateTime date)
    {
        var value = date.ToString("yyyy-MM-dd");
        ImGui.SetNextItemWidth(120 * ImGuiHelpers.GlobalScale);
        var changed = ImGui.InputText($"{label}##CurrencyTrackerDate", ref value, 16);
        if (changed && DateTime.TryParseExact(value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var parsed))
        {
            date = parsed;
            return true;
        }

        return false;
    }
}
