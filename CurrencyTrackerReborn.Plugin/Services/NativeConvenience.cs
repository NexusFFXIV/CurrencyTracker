using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Windowing;
using Dalamud.Game.NativeWrapper;
using Dalamud.Utility;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using System.Collections.Concurrent;
using System.Numerics;

namespace CurrencyTrackerReborn.Services;

internal static class LocalPlayerState
{
    public static ulong ContentID => DalamudServices.Instance().PlayerState.ContentId;
    public static string CharacterName => DalamudServices.Instance().PlayerState.CharacterName;
}

internal static class GameState
{
    public static bool IsLoggedIn => DalamudServices.Instance().ClientState.IsLoggedIn;
    public static uint TerritoryType => DalamudServices.Instance().ClientState.TerritoryType;
    public static World HomeWorldData => DalamudServices.Instance().PlayerState.HomeWorld.Value;
    public static uint ContentFinderCondition => DalamudServices.Instance().DutyState.ContentFinderCondition.RowId;
    public static ContentFinderCondition ContentFinderConditionData => DalamudServices.Instance().DutyState.ContentFinderCondition.Value;
    public static FFXIVClientStructs.FFXIV.Client.Enums.TerritoryIntendedUse CurrentTerritoryIntendedUse =>
        (FFXIVClientStructs.FFXIV.Client.Enums.TerritoryIntendedUse)LuminaGetter.GetRow<TerritoryType>(TerritoryType).GetValueOrDefault().TerritoryIntendedUse.RowId;
}

internal static class LuminaGetter
{
    public static IEnumerable<T> Get<T>() where T : struct, IExcelRow<T> => DalamudServices.Instance().DataManager.GetExcelSheet<T>()?.ToList() ?? [];
    public static T? GetRow<T>(uint id) where T : struct, IExcelRow<T> => DalamudServices.Instance().DataManager.GetExcelSheet<T>()?.GetRowOrDefault(id);
}

internal static class LuminaWrapper
{
    public static string GetItemName(uint id) => LuminaGetter.GetRow<Item>(id)?.Name.ToString() ?? string.Empty;
}

internal static class Throttler
{
    public static readonly ThrottlerState Shared = new();
}

internal sealed class ThrottlerState
{
    private readonly ConcurrentDictionary<string, long> lastCalls = new();
    public bool Throttle(string key, int milliseconds = 100)
    {
        var now = Stopwatch.GetTimestamp();
        while (true)
        {
            if (!lastCalls.TryGetValue(key, out var previous))
            {
                if (lastCalls.TryAdd(key, now)) return true;
                continue;
            }
            if ((now - previous) * 1000 / Stopwatch.Frequency < milliseconds) return false;
            if (lastCalls.TryUpdate(key, now, previous)) return true;
        }
    }
}

internal static class TargetManager
{
    public static IGameObject? Target => DalamudServices.Instance().TargetManager.Target;
    public static IGameObject? PreviousTarget => DalamudServices.Instance().TargetManager.PreviousTarget;
}

internal static unsafe class AddonHelper
{
    public static bool TryGetByName(string name, out AtkUnitBase* addon)
    {
        addon = DalamudServices.Instance().GameGui.GetAddonByName<AtkUnitBase>(name, 1);
        return addon != null && addon->IsVisible;
    }
}

internal static unsafe class Addons
{
    public static AtkUnitBase* Trade => DalamudServices.Instance().GameGui.GetAddonByName<AtkUnitBase>("Trade", 1);
    public static AtkUnitBase* TripleTriad => DalamudServices.Instance().GameGui.GetAddonByName<AtkUnitBase>("TripleTriadResult", 1);
    public static AtkUnitBase* TripleTriadResult => TripleTriad;
    public static AtkUnitBase* SelectYesno => DalamudServices.Instance().GameGui.GetAddonByName<AtkUnitBase>("SelectYesno", 1);
}

internal sealed class PluginWindowManager
{
    private static readonly PluginWindowManager instance = new();
    private readonly WindowSystem windows = new("CurrencyTrackerReborn");
    private readonly Dictionary<Type, Window> items = new();

    private PluginWindowManager() => DalamudServices.Instance().UIBuilder.Draw += windows.Draw;
    public static PluginWindowManager Instance() => instance;
    public T AddWindow<T>() where T : Window, new()
    {
        if (items.TryGetValue(typeof(T), out var existing)) return (T)existing;
        var window = new T();
        items[typeof(T)] = window;
        windows.AddWindow(window);
        return window;
    }
    public T? Get<T>() where T : Window => items.GetValueOrDefault(typeof(T)) as T;
    public void RemoveWindow<T>() where T : Window
    {
        if (!items.Remove(typeof(T), out var window)) return;
        windows.RemoveWindow(window);
        (window as IDisposable)?.Dispose();
    }
}

internal static class ImGuiOm
{
    public static bool ButtonIcon(string id, FontAwesomeIcon icon, string tooltip = "", bool small = false)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        var clicked = ImGui.Button($"{icon.ToIconString()}##{id}");
        ImGui.PopFont();
        if (!string.IsNullOrEmpty(tooltip) && ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return clicked;
    }
    public static bool ButtonIconSelectable(string id, FontAwesomeIcon icon, string tooltip = "", bool small = false)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        var clicked = ImGui.Button($"{icon.ToIconString()}##{id}");
        ImGui.PopFont();
        if (!string.IsNullOrEmpty(tooltip) && ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return clicked;
    }
    public static bool ButtonIconWithTextVertical(FontAwesomeIcon icon, string text, bool small = false)
    {
        var iconFont = UiBuilder.IconFont;
        var iconText = icon.ToIconString();
        var fontSize = ImGui.GetFontSize();

        ImGui.PushFont(iconFont);
        var iconSize = ImGui.CalcTextSize(iconText);
        ImGui.PopFont();

        var textSize = ImGui.CalcTextSize(text);
        var style = ImGui.GetStyle();
        var buttonSize = new Vector2(
            Math.Max(iconSize.X, textSize.X) + style.FramePadding.X * 2,
            iconSize.Y + textSize.Y + style.ItemInnerSpacing.Y + style.FramePadding.Y * 2);

        var clicked = ImGui.Button("##ButtonIconWithTextVertical", buttonSize);
        var buttonMin = ImGui.GetItemRectMin();
        var drawList = ImGui.GetWindowDrawList();
        var textColor = ImGui.GetColorU32(ImGuiCol.Text);
        drawList.AddText(iconFont, fontSize,
            buttonMin + new Vector2((buttonSize.X - iconSize.X) * 0.5f, style.FramePadding.Y),
            textColor, iconText);
        drawList.AddText(ImGui.GetFont(), fontSize,
            buttonMin + new Vector2((buttonSize.X - textSize.X) * 0.5f,
                style.FramePadding.Y + iconSize.Y + style.ItemInnerSpacing.Y),
            textColor, text);

        if (ImGui.IsItemHovered()) ImGui.SetTooltip(text);
        return clicked;
    }
    public static void HelpMarker(string text, float size = 20f, FontAwesomeIcon icon = FontAwesomeIcon.QuestionCircle, bool sameLine = true)
    {
        if (sameLine) ImGui.SameLine();
        ImGui.PushFont(UiBuilder.IconFont);
        ImGui.TextDisabled(icon.ToIconString());
        ImGui.PopFont();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(text);
    }
    public static void TooltipHover(string text) { if (ImGui.IsItemHovered()) ImGui.SetTooltip(text); }
    public static bool Selectable(string text, bool selected = false, ImGuiSelectableFlags flags = ImGuiSelectableFlags.None) => ImGui.Selectable(text, selected, flags);
    // Keep this selectable inside its current table column. Spanning all columns
    // lets the first header labels take hover/clicks away from controls in later columns.
    public static bool SelectableFillCell(string text) => ImGui.Selectable(text, false);
    public static bool SelectableIconCentered(string id, FontAwesomeIcon icon, bool selected = false, ImGuiSelectableFlags flags = ImGuiSelectableFlags.None, bool disabled = false)
    {
        ImGui.BeginDisabled(disabled);
        ImGui.PushFont(UiBuilder.IconFont);
        var result = ImGui.Selectable($"{icon.ToIconString()}##{id}", selected, flags);
        ImGui.PopFont();
        ImGui.EndDisabled();
        return result;
    }
    public static bool SelectableImageWithText(ImTextureID texture, Vector2 size, string text, bool selected)
    {
        ImGui.Image(texture, size);
        ImGui.SameLine();
        return ImGui.Selectable(text, selected);
    }
    public static bool CheckboxColored(string label, ref bool value) => ImGui.Checkbox(label, ref value);
    public static void ClickToCopy(string text, ImGuiMouseButton button, ImGuiKey? modifier, ImGuiKey key)
    {
        if (ImGui.IsItemClicked(button) && (modifier == null || ImGui.IsKeyDown(modifier.Value)) && ImGui.IsKeyDown(key)) ImGui.SetClipboardText(text);
    }
    public static void Text(string text) => ImGui.Text(text);
    public static void TextCentered(string text) { ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(text).X) / 2); ImGui.Text(text); }
    public static void CenterAlignFor(float width) => ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (ImGui.GetContentRegionAvail().X - width) / 2);
}

internal static unsafe class AtkAddonExtensions
{
    public static AtkUnitBase* ToStruct(this AtkUnitBasePtr addon) => (AtkUnitBase*)addon.Address;
    public static bool IsAddonAndNodesReady(AtkUnitBase* addon) => addon != null && addon->IsVisible && addon->RootNode != null;
    public static string GetWindowTitle(AtkUnitBase* addon, (uint, uint)? nodeIDs = null)
    {
        if (addon == null) return string.Empty;
        var firstId = nodeIDs?.Item1 ?? 4;
        var secondId = nodeIDs?.Item2 ?? 5;
        var first = addon->GetTextNodeById(firstId);
        var second = addon->GetTextNodeById(secondId);
        var firstText = first == null ? string.Empty : first->NodeText.StringPtr.AsDalamudSeString().TextValue;
        var secondText = second == null ? string.Empty : second->NodeText.StringPtr.AsDalamudSeString().TextValue;
        return string.IsNullOrEmpty(secondText) ? firstText : $"{firstText} {secondText}".Trim();
    }
}

internal static class CollectionExtensions
{
    public static void ForEach<T>(this IEnumerable<T> source, Action<T> action)
    {
        foreach (var item in source) action(item);
    }
}
