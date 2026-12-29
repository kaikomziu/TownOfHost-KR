using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TMPro;
using TownOfHost.Modules.OptionItems.Interfaces;
using TownOfHost.Templates;
using UnityEngine;
using static TownOfHost.Translator;
using Object = UnityEngine.Object;

namespace TownOfHost;

/// <summary>
/// 役職の設定画面(SuperNewRoles の設定画面の「左に分類・中央に役職の一覧・右に詳しい設定」という形を参考に、
/// 画像素材を使わずに作ったもの)
/// </summary>
public static class OptionsUi
{
    private static GameObject root;
    private static GameSettingMenu owner;
    private static Transform content;
    private static readonly List<GameObject> hidden = new();

    private static TabGroup tab = TabGroup.MainSettings;
    /// <summary>選択中のカード。null は「共通設定」</summary>
    private static OptionItem selected;
    private static int listScroll;
    private static int detailScroll;
    private static bool dirty;

    private const int Columns = 3;
    private const int CardRows = 9;
    private const int WideRows = 11;
    private const int DetailRows = 7;
    private const int OrderBack = 500;
    private const int OrderPanel = 510;
    private const int OrderItem = 520;

    private static readonly Color Accent = new(1f, 0.55f, 0f, 1f);
    private static readonly Color Back = new(0.07f, 0.07f, 0.09f, 0.98f);
    private static readonly Color Panel = new(0.13f, 0.13f, 0.17f, 1f);
    private static readonly Color Item = new(0.22f, 0.22f, 0.28f, 1f);
    private static readonly Color Hover = new(0.34f, 0.34f, 0.43f, 1f);

    private static readonly (TabGroup Tab, string Key)[] Tabs =
    {
        (TabGroup.MainSettings, "TabGroup.MainSettings"),
        (TabGroup.ImpostorRoles, "TabGroup.ImpostorRoles"),
        (TabGroup.CrewmateRoles, "TabGroup.CrewmateRoles"),
        (TabGroup.NeutralRoles, "TabGroup.NeutralRoles"),
        (TabGroup.Addons, "TabGroup.Addons"),
    };

    public static bool IsOpen => root != null;

    public static void Open(GameSettingMenu menu)
    {
        Close();
        owner = menu;

        // 後ろのバニラの画面は、押せないようにいったん隠す
        hidden.Clear();
        for (var i = 0; i < menu.transform.childCount; i++)
        {
            var child = menu.transform.GetChild(i).gameObject;
            if (!child.activeSelf) continue;
            hidden.Add(child);
            child.SetActive(false);
        }

        // 設定メニューの中に置く(位置と描画カメラが合い、メニューが閉じれば一緒に消える)
        root = UiKit.Node(menu.transform, "TOHOptionsUi", new Vector3(0f, 0f, -10f));
        var camera = Camera.main;
        var width = camera.orthographicSize * 2f * camera.aspect;
        var parentScale = menu.transform.lossyScale.x;
        root.transform.localScale = Vector3.one * (Mathf.Min(1f, width / 10.4f) / (parentScale > 0f ? parentScale : 1f));

        // 後ろへのクリックを止める板
        UiKit.Button(root.transform, "Back", new Vector3(0f, 0f, 0.2f), new Vector2(10.3f, 5.8f), Back, Back, null, 1f, OrderBack, (Action)(() => { }));
        content = UiKit.Node(root.transform, "Content", Vector3.zero).transform;

        listScroll = detailScroll = 0;
        Draw();
    }

    public static void Close()
    {
        if (root != null) Object.Destroy(root);
        root = null;
        foreach (var child in hidden)
            if (child != null) child.SetActive(true);
        hidden.Clear();
    }

    public static void Update()
    {
        if (root == null) return;
        if (owner == null || !owner.gameObject.activeInHierarchy)
        {
            Close();
            return;
        }

        var wheel = Input.mouseScrollDelta.y;
        if (wheel != 0f)
        {
            var mouse = root.transform.InverseTransformPoint(Camera.main.ScreenToWorldPoint(Input.mousePosition));
            var step = wheel > 0f ? -1 : 1;
            if (tab != TabGroup.MainSettings && mouse.x > 1.1f) detailScroll = Mathf.Max(0, detailScroll + step);
            else listScroll = Mathf.Max(0, listScroll + step);
            dirty = true;
        }

        if (dirty) Draw();
    }

    private static bool IsShown(OptionItem option)
    {
        if (option.IsHiddenOn(Options.CurrentGameMode)) return false;
        for (var parent = option.Parent; parent != null; parent = parent.Parent)
            if (!parent.GetBool()) return false;
        return true;
    }

    private static IReadOnlyList<OptionItem> OptionsOf(TabGroup group) => group switch
    {
        TabGroup.ImpostorRoles => OptionItem.ImpostorRoleOptions,
        TabGroup.CrewmateRoles => OptionItem.CrewmateRoleOptions,
        TabGroup.NeutralRoles => OptionItem.NeutralRoleOptions,
        TabGroup.Addons => OptionItem.AddOnOptions,
        _ => OptionItem.MainOptions,
    };

    private static OptionItem TopOf(OptionItem option)
    {
        while (option.Parent != null) option = option.Parent;
        return option;
    }

    private static void Draw()
    {
        dirty = false;
        UiKit.Clear(content);

        DrawSidebar();
        if (tab == TabGroup.MainSettings)
        {
            var rows = OptionsOf(tab).Where(IsShown).ToList();
            DrawRows(rows, ref listScroll, WideRows, new Vector3(1.05f, 0f, 0f), 7.9f);
        }
        else
        {
            DrawCards();
            DrawDetail();
        }
    }

    private static void DrawSidebar()
    {
        UiKit.Box(content, "Sidebar", new Vector3(-4.1f, 0f, 0f), new Vector2(1.9f, 5.6f), Panel, OrderPanel);
        UiKit.Text(content, $"<b><color={Main.ModColor}>{Main.ModName}</color></b>\n<size=65%>v{Main.PluginVersion}</size>",
            new Vector3(-4.1f, 2.4f, -0.1f), new Vector2(1.75f, 0.6f), 2.2f, OrderItem);

        var y = 1.75f;
        foreach (var (group, key) in Tabs)
        {
            var target = group;
            var current = target == tab;
            UiKit.Button(content, key, new Vector3(-4.1f, y, -0.1f), new Vector2(1.7f, 0.46f),
                current ? Accent : Item, current ? Accent : Hover, GetString(key), 1.9f, OrderItem, (Action)(() =>
                {
                    tab = target;
                    selected = null;
                    listScroll = detailScroll = 0;
                    dirty = true;
                }));
            y -= 0.54f;
        }
        UiKit.Text(content, GetString("OptionsUi.Help"), new Vector3(-4.1f, -1.6f, -0.1f), new Vector2(1.75f, 0.5f), 1.2f, OrderItem);
        UiKit.Button(content, "Close", new Vector3(-4.1f, -2.4f, -0.1f), new Vector2(1.7f, 0.46f), Item, Hover, GetString("OptionsUi.Close"), 1.9f, OrderItem,
            (Action)Close);
    }

    private static void DrawCards()
    {
        UiKit.Box(content, "List", new Vector3(-0.95f, 0f, 0f), new Vector2(4.2f, 5.6f), Panel, OrderPanel);

        var all = OptionsOf(tab);
        var cards = new List<OptionItem>();
        // null は「共通設定」(役職に属さない設定をまとめたもの)
        if (all.Any(o => o.Parent == null && o is not IRoleOptionItem && IsShown(o))) cards.Add(null);
        cards.AddRange(all.Where(o => o is IRoleOptionItem && IsShown(o)));
        if (cards.Count > 0 && !cards.Contains(selected)) selected = cards[0];

        var rowCount = (cards.Count + Columns - 1) / Columns;
        listScroll = Mathf.Clamp(listScroll, 0, Mathf.Max(0, rowCount - CardRows));

        var start = listScroll * Columns;
        for (var i = 0; i < Columns * CardRows && start + i < cards.Count; i++)
        {
            var option = cards[start + i];
            var position = new Vector3(-2.3f + (i % Columns) * 1.35f, 2.35f - (i / Columns) * 0.56f, -0.1f);

            string label;
            Color color;
            if (option == null)
            {
                label = GetString("OptionsUi.Common");
                color = Item;
            }
            else
            {
                var role = (IRoleOptionItem)option;
                var count = option.Children.FirstOrDefault(c => c.Name == "Maximum")?.GetString();
                var enabled = option.GetBool();
                label = enabled
                    ? $"<b>{option.GetName(true)}</b>\n<size=65%>{option.GetString()}{(count == null ? "" : $" / {count}")}</size>"
                    : option.GetName(true);
                color = enabled
                    ? Color.Lerp(role.RoleColor, Color.black, 0.35f)
                    : Color.Lerp(role.RoleColor, Item, 0.8f);
                color.a = 1f;
            }

            var target = option;
            var button = UiKit.Button(content, "Card", position, new Vector2(1.28f, 0.5f), color, Color.Lerp(color, Color.white, 0.25f),
                label, 1.6f, OrderItem, (Action)(() =>
                {
                    selected = target;
                    detailScroll = 0;
                    dirty = true;
                }));
            if (ReferenceEquals(option, selected))
                UiKit.Box(button.transform, "Mark", new Vector3(0f, -0.22f, -0.02f), new Vector2(1.1f, 0.07f), Accent, OrderItem + 2);
        }
        DrawScrollHint(listScroll, rowCount, CardRows, new Vector3(-0.95f, -2.65f, -0.1f));
    }

    private static void DrawDetail()
    {
        UiKit.Box(content, "Detail", new Vector3(3.1f, 0f, 0f), new Vector2(3.8f, 5.6f), Panel, OrderPanel);

        var all = OptionsOf(tab);
        List<OptionItem> rows;
        string title, description;
        if (selected == null)
        {
            rows = all.Where(o => TopOf(o) is not IRoleOptionItem && IsShown(o)).ToList();
            title = GetString("OptionsUi.Common");
            description = GetString("OptionsUi.CommonInfo");
        }
        else
        {
            rows = all.Where(o => ReferenceEquals(TopOf(o), selected) && IsShown(o)).ToList();
            var role = (IRoleOptionItem)selected;
            title = selected.GetName();
            description = GetString($"{role.RoleId}InfoLong");
            if (!selected.GetBool()) description += $"\n<color=#ffcc66>{GetString("OptionsUi.EnableHint")}</color>";
        }

        UiKit.Text(content, $"<b>{title}</b>", new Vector3(3.1f, 2.5f, -0.1f), new Vector2(3.6f, 0.4f), 2.6f, OrderItem);
        UiKit.Text(content, description, new Vector3(3.1f, 1.6f, -0.1f), new Vector2(3.55f, 1.3f), 1.5f, OrderItem,
            TextAlignmentOptions.TopLeft, true);
        DrawRows(rows, ref detailScroll, DetailRows, new Vector3(3.1f, -0.8f, 0f), 3.65f);
    }

    /// <summary>「名前 ◀ 値 ▶」の行を並べる。center は表示する範囲の中心</summary>
    private static void DrawRows(List<OptionItem> rows, ref int scroll, int visible, Vector3 center, float width)
    {
        scroll = Mathf.Clamp(scroll, 0, Mathf.Max(0, rows.Count - visible));
        var wide = width > 5f;
        var spacing = wide ? 0.48f : 0.46f;
        var top = center.y + (visible - 1) * spacing / 2f;
        var valueWidth = wide ? 1.6f : 0.85f;
        const float arrow = 0.36f;

        for (var i = 0; i < visible && scroll + i < rows.Count; i++)
        {
            var option = rows[scroll + i];
            var y = top - i * spacing;
            var depth = 0;
            for (var parent = option.Parent; parent != null; parent = parent.Parent) depth++;

            UiKit.Box(content, "Row", new Vector3(center.x, y, -0.05f), new Vector2(width, spacing - 0.05f), Item, OrderItem);

            var right = center.x + width / 2f;
            var nextX = right - arrow / 2f - 0.05f;
            var valueX = nextX - arrow / 2f - valueWidth / 2f;
            var prevX = valueX - valueWidth / 2f - arrow / 2f;
            var left = center.x - width / 2f + 0.12f + depth * 0.14f;
            var nameWidth = prevX - arrow / 2f - left - 0.06f;

            var name = selected != null && tab != TabGroup.MainSettings && option is IRoleOptionItem
                ? GetString("OptionsUi.Chance")
                : option.GetName(option is IRoleOptionItem && !wide);
            UiKit.Text(content, name, new Vector3(left + nameWidth / 2f, y, -0.1f), new Vector2(nameWidth, spacing - 0.06f), 1.6f,
                OrderItem + 2, TextAlignmentOptions.Left, true);
            UiKit.Text(content, option.GetString(), new Vector3(valueX, y, -0.1f), new Vector2(valueWidth, spacing - 0.08f), 1.6f, OrderItem + 2);

            var target = option;
            UiKit.Button(content, "Prev", new Vector3(prevX, y, -0.1f), new Vector2(arrow, spacing - 0.1f), Hover, Accent, "<", 2f,
                OrderItem + 3, (Action)(() => Change(target, -1)));
            UiKit.Button(content, "Next", new Vector3(nextX, y, -0.1f), new Vector2(arrow, spacing - 0.1f), Hover, Accent, ">", 2f,
                OrderItem + 3, (Action)(() => Change(target, 1)));
        }
        DrawScrollHint(scroll, rows.Count, visible, new Vector3(center.x, center.y - visible * spacing / 2f - 0.08f, -0.1f));
    }

    private static void DrawScrollHint(int scroll, int total, int visible, Vector3 position)
    {
        if (total <= visible) return;
        var up = scroll > 0 ? "▲" : "　";
        var down = scroll < total - visible ? "▼" : "　";
        UiKit.Text(content, $"{up} {down}", position, new Vector2(1f, 0.2f), 1.2f, OrderItem + 2);
    }

    private static void Change(OptionItem option, int direction)
    {
        var shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        option.SetValue(option.CurrentValue + direction * (shift ? 5 : 1));
        dirty = true;
    }
}

[HarmonyPatch(typeof(ModManager), nameof(ModManager.LateUpdate))]
internal static class OptionsUiUpdatePatch
{
    public static void Postfix() => OptionsUi.Update();
}
