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
/// 役職の設定画面。「左に分類・中央に役職の一覧・右に詳しい設定」の形(SuperNewRoles を参考)に、
/// 分類ごとの色分けと動き(EndlessHostRoles の見やすさを参考)を付けたもの。コードは独自に書いている
/// </summary>
public static partial class OptionsUi
{
    private static GameObject root;
    private static GameSettingMenu owner;
    private static Transform sidebar;
    private static Transform content;
    private static Transform indicator;
    private static readonly List<GameObject> hidden = new();

    /// <summary>左の分類。役職などの中身は TabGroup と対応する</summary>
    private enum Page { Search, Presets, Game, Main, Impostor, Madmate, Crewmate, Neutral, Addons }

    private static Page page = Page.Game;
    private static TabGroup tab => page switch
    {
        Page.Impostor => TabGroup.ImpostorRoles,
        Page.Madmate => TabGroup.MadmateRoles,
        Page.Crewmate => TabGroup.CrewmateRoles,
        Page.Neutral => TabGroup.NeutralRoles,
        Page.Addons => TabGroup.Addons,
        _ => TabGroup.MainSettings,
    };
    private static bool IsRolePage => page >= Page.Impostor;
    private static string query = "";
    private static string composition = "";
    /// <summary>選択中のカード。null は「共通設定」</summary>
    private static OptionItem selected;
    private static int listScroll;
    private static int detailScroll;
    private static bool dirty;
    private static bool closing;

    // 次に描くときに、どこを動かすか
    private static bool animateList;
    private static bool animateDetail;
    private static float listSlide;
    private static object changed;

    private const int Columns = 3;
    private const int CardRows = 8;
    private const int WideRows = 10;
    private const int DetailRows = 7;
    private const int OrderBack = 500;
    private const int OrderPanel = 510;
    private const int OrderItem = 520;

    private static readonly Color Back = new(0.05f, 0.05f, 0.08f, 0.98f);
    private static readonly Color Panel = new(0.10f, 0.11f, 0.16f, 1f);
    private static readonly Color Item = new(0.17f, 0.18f, 0.25f, 1f);
    private static readonly Color ItemAlt = new(0.145f, 0.155f, 0.22f, 1f);
    private static readonly Color Pill = new(0.08f, 0.09f, 0.13f, 1f);
    private static readonly Color Hover = new(0.30f, 0.32f, 0.44f, 1f);
    private static readonly Color Muted = new(0.62f, 0.65f, 0.75f, 1f);
    private static readonly Color On = new(0.45f, 0.95f, 0.6f, 1f);

    private static readonly (Page Page, string Key, Color Color)[] Tabs =
    {
        (Page.Search, "OptionsUi.Search", new(0.75f, 0.6f, 1f, 1f)),
        (Page.Presets, "OptionsUi.Presets", new(0.55f, 0.72f, 1f, 1f)),
        (Page.Game, "OptionsUi.Game", new(0.82f, 0.85f, 0.95f, 1f)),
        (Page.Main, "TabGroup.MainSettings", new(1f, 0.62f, 0.18f, 1f)),
        (Page.Impostor, "TabGroup.ImpostorRoles", new(1f, 0.33f, 0.36f, 1f)),
        (Page.Madmate, "TabGroup.MadmateRoles", new(0.88f, 0.48f, 0.82f, 1f)),
        (Page.Crewmate, "TabGroup.CrewmateRoles", new(0.45f, 0.85f, 1f, 1f)),
        (Page.Neutral, "TabGroup.NeutralRoles", new(1f, 0.83f, 0.30f, 1f)),
        (Page.Addons, "TabGroup.Addons", new(0.45f, 0.95f, 0.55f, 1f)),
    };

    private static Color Accent => Tabs.First(t => t.Page == page).Color;
    private static float TabY(int index) => 1.96f - index * 0.385f;

    public static bool IsOpen => root != null;
    /// <summary>外から設定が変わった時に、描き直す</summary>
    public static void Refresh() => dirty = true;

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

        // 後ろへのクリックを止める板(動かさない・色も変えない)
        UiKit.Button(root.transform, "Back", new Vector3(0f, 0f, 0.2f), new Vector2(10.3f, 5.8f), Back, Back, null, 1f, OrderBack, (Action)(() => { }), 0f);
        sidebar = UiKit.Node(root.transform, "Sidebar", Vector3.zero).transform;
        content = UiKit.Node(root.transform, "Content", Vector3.zero).transform;

        var index = Array.FindIndex(Tabs, t => t.Page == page);
        indicator = UiKit.Box(root.transform, "Indicator", new Vector3(-4.98f, TabY(index), -0.3f), new Vector2(0.09f, 0.32f), Accent, OrderItem + 6).transform;

        listScroll = detailScroll = 0;
        closing = false;
        animateList = animateDetail = true;
        listSlide = 0f;
        // 中身を描く前に呼ぶ(中身のフェードは、それぞれの部品に任せる)
        UiTween.PopIn(root, 0.92f);
        DrawSidebar();
        Draw();
        composition = "";
        if (page == Page.Search) Input.imeCompositionMode = IMECompositionMode.On;
    }

    public static void Close()
    {
        Input.imeCompositionMode = IMECompositionMode.Auto;
        if (root != null) Object.Destroy(root);
        root = null;
        closing = false;
        foreach (var child in hidden)
            if (child != null) child.SetActive(true);
        hidden.Clear();
    }

    private static void CloseAnimated()
    {
        if (closing || root == null) return;
        closing = true;
        UiTween.PopOut(root, () =>
        {
            var menu = owner;
            Close();
            // 「戻る」はゲーム設定そのものを閉じる
            if (menu != null) menu.Close();
        });
    }

    public static void Update()
    {
        if (root == null) return;
        if (owner == null || !owner.gameObject.activeInHierarchy)
        {
            Close();
            return;
        }

        var wheel = closing ? 0f : Input.mouseScrollDelta.y;
        if (wheel != 0f)
        {
            var mouse = root.transform.InverseTransformPoint(Camera.main.ScreenToWorldPoint(Input.mousePosition));
            var step = wheel > 0f ? -1 : 1;
            if (IsRolePage && mouse.x > 1.1f) detailScroll = Mathf.Max(0, detailScroll + step);
            else
            {
                listScroll = Mathf.Max(0, listScroll + step);
                listSlide = step * 0.18f;
            }
            dirty = true;
        }

        if (page == Page.Search && !closing) ReadKeyboard();
        if (IsRolePage && !closing) ReadRightClick();
        // 「もう一度で全OFF」の表示は、時間が過ぎたら戻す
        if (offArmedAt > 0f && !OffArmed) { offArmedAt = -10f; dirty = true; }
        if (dirty && !closing) Draw();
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
        TabGroup.MadmateRoles => OptionItem.MadmateRoleOptions,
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

    private static void DrawSidebar()
    {
        UiKit.Clear(sidebar);
        UiKit.Box(sidebar, "Panel", new Vector3(-4.1f, 0f, 0f), new Vector2(1.95f, 5.6f), Panel, OrderPanel);
        UiKit.Text(sidebar, $"<b><color={Main.ModColor}>{Main.ModName}</color></b>\n<size=65%><color=#9ea6bf>v{Main.PluginVersion}</color></size>",
            new Vector3(-4.1f, 2.4f, -0.1f), new Vector2(1.8f, 0.6f), 2.3f, OrderItem);

        for (var i = 0; i < Tabs.Length; i++)
        {
            var (target, key, color) = Tabs[i];
            var current = target == page;
            var fill = current ? Color.Lerp(Item, color, 0.38f) : Panel;
            var button = UiKit.Button(sidebar, key, new Vector3(-4.1f, TabY(i), -0.1f), new Vector2(1.72f, 0.355f),
                fill, current ? fill : Item, null, 1f, OrderItem, (Action)(() => SelectPage(target)));

            var iconName = target switch
            {
                Page.Main => "MainSettings", Page.Impostor => "ImpostorRoles", Page.Madmate => "ImpostorRoles", Page.Crewmate => "CrewmateRoles",
                Page.Neutral => "NeutralRoles", Page.Addons => "Addons", _ => null,
            };
            if (iconName == null)
                UiKit.Box(button.transform, "Dot", new Vector3(-0.57f, 0f, -0.02f), new Vector2(0.17f, 0.17f), color, OrderItem + 2);
            else
            {
                var icon = UiKit.Node(button.transform, "Icon", new Vector3(-0.57f, 0f, -0.02f)).AddComponent<SpriteRenderer>();
                icon.sprite = Utils.LoadSprite($"TownOfHost.Resources.TabIcon_{iconName}.png", 100f);
                icon.sortingOrder = OrderItem + 2;
                if (icon.sprite != null)
                    icon.transform.localScale = Vector3.one * (0.3f / Mathf.Max(0.01f, icon.sprite.bounds.size.x));
            }

            var label = current ? $"<b>{GetString(key)}</b>" : $"<color=#b6bdd4>{GetString(key)}</color>";
            UiKit.Text(button.transform, label, new Vector3(0.18f, 0f, -0.02f), new Vector2(1.1f, 0.34f), 1.75f, OrderItem + 2,
                TextAlignmentOptions.Left);
        }

        UiKit.Text(sidebar, $"<color=#8a92ab>{GetString(IsRolePage ? "OptionsUi.HelpRoles" : "OptionsUi.Help")}</color>", new Vector3(-4.1f, -1.56f, -0.1f), new Vector2(1.75f, 0.46f), 1.15f, OrderItem);
        // 念のため、元の画面にも戻れるようにしておく(左の「TOH設定」で、ここへ戻れる)
        UiKit.Button(sidebar, "Vanilla", new Vector3(-4.1f, -1.99f, -0.1f), new Vector2(1.7f, 0.36f), Pill, Hover,
            $"<color=#9ea6bf>{GetString("OptionsUi.Vanilla")}</color>", 1.4f, OrderItem, (Action)Close);
        UiKit.Button(sidebar, "Close", new Vector3(-4.1f, -2.46f, -0.1f), new Vector2(1.7f, 0.44f), Item, Hover, GetString("OptionsUi.Close"), 1.9f, OrderItem,
            (Action)CloseAnimated);
    }

    private static void SelectPage(Page target)
    {
        if (page == target || closing) return;
        page = target;
        selected = null;
        listScroll = detailScroll = 0;
        offArmedAt = -10f;
        animateList = animateDetail = true;
        dirty = true;
        composition = "";
        Input.imeCompositionMode = page == Page.Search ? IMECompositionMode.On : IMECompositionMode.Auto;

        var index = Array.FindIndex(Tabs, t => t.Page == target);
        indicator.GetComponent<SpriteRenderer>().color = Accent;
        UiTween.MoveY(indicator, TabY(index));
        DrawSidebar();
    }

    private static void Draw()
    {
        dirty = false;
        UiKit.Clear(content);
        cardAreas.Clear();

        if (page == Page.Search) DrawSearch();
        else if (page == Page.Presets) DrawPresets();
        else if (page == Page.Game) DrawRowsPage(GameRows());
        else if (page == Page.Main) DrawRowsPage(OptionsOf(tab).Where(IsShown).Select(o => RowOf(o, false)).ToList());
        else
        {
            DrawCards();
            DrawDetail();
        }
        animateList = animateDetail = false;
        listSlide = 0f;
        changed = null;
    }

    private static Transform Group(string name) => UiKit.Node(content, name, Vector3.zero).transform;

    private static void Header(Transform parent, string title, string note, float x, float width)
    {
        UiKit.Box(parent, "HeaderLine", new Vector3(x, 2.27f, -0.08f), new Vector2(width - 0.3f, 0.045f), Accent, OrderItem);
        UiKit.Text(parent, $"<b>{title}</b>", new Vector3(x - 0.2f * width, 2.52f, -0.1f), new Vector2(width * 0.55f, 0.36f), 2.5f, OrderItem,
            TextAlignmentOptions.Left);
        if (note != null)
            UiKit.Text(parent, $"<color=#9ea6bf>{note}</color>", new Vector3(x + 0.28f * width, 2.5f, -0.1f), new Vector2(width * 0.38f, 0.3f), 1.5f, OrderItem,
                TextAlignmentOptions.Right);
    }

    /// <summary>右側いっぱいに使うページの土台</summary>
    private static (Transform Group, Transform Body) WidePage(string title, string note)
    {
        var group = Group("Wide");
        UiKit.Box(group, "Panel", new Vector3(1.05f, 0f, 0f), new Vector2(8.0f, 5.6f), Panel, OrderPanel);
        var body = UiKit.Node(group, "Body", Vector3.zero).transform;
        Header(group, title, note, 1.05f, 7.8f);
        return (group, body);
    }

    private static void AnimateWide(Transform group, Transform body)
    {
        if (animateList) UiTween.SlideIn(group.gameObject, new Vector3(0.45f, 0f, 0f));
        else if (listSlide != 0f) UiTween.SlideIn(body.gameObject, new Vector3(0f, -listSlide, 0f), 0.18f);
    }

    private static void DrawRowsPage(List<Row> rows)
    {
        var note = page == Page.Game && rows.Count == 0 ? GetString("OptionsUi.ClassicOnly") : null;
        var (group, body) = WidePage(GetString(Tabs.First(t => t.Page == page).Key), note);
        DrawRows(body, rows, ref listScroll, WideRows, new Vector3(1.05f, -0.12f, 0f), 7.7f);
        AnimateWide(group, body);
    }

    private static void DrawCards()
    {
        var group = Group("List");
        UiKit.Box(group, "Panel", new Vector3(-0.95f, 0f, 0f), new Vector2(4.2f, 5.6f), Panel, OrderPanel);
        var body = UiKit.Node(group, "Body", Vector3.zero).transform;

        var all = OptionsOf(tab);
        var cards = new List<OptionItem>();
        // null は「共通設定」(役職に属さない設定をまとめたもの)
        if (all.Any(o => o.Parent == null && o is not IRoleOptionItem && IsShown(o))) cards.Add(null);
        var allRoles = all.Where(o => o is IRoleOptionItem && IsShown(o)).ToList();
        cards.AddRange(allRoles.Where(o => !onlyEnabled || o.GetBool()));
        if (cards.Count > 0 && !cards.Contains(selected)) selected = cards[0];

        Header(group, GetString(Tabs.First(t => t.Page == page).Key),
            string.Format(GetString("OptionsUi.EnabledCount"), allRoles.Count(r => r.GetBool()), allRoles.Count), -0.95f, 4.1f);

        var rowCount = (cards.Count + Columns - 1) / Columns;
        listScroll = Mathf.Clamp(listScroll, 0, Mathf.Max(0, rowCount - CardRows));

        var start = listScroll * Columns;
        for (var i = 0; i < Columns * CardRows && start + i < cards.Count; i++)
        {
            var option = cards[start + i];
            var position = new Vector3(-2.3f + (i % Columns) * 1.35f, 1.95f - (i / Columns) * 0.57f, -0.1f);
            var card = DrawCard(body, option, position);
            if (option != null) cardAreas.Add((position, option));
            // タブを切り替えたときは、上の段から順に表れる
            if (animateList) UiTween.PopIn(card, 0.7f, 0.25f, (i / Columns) * 0.025f);
        }
        DrawScrollBar(body, listScroll, rowCount, CardRows, 1.08f, 1.95f, -2.04f);
        DrawRoleButtons(group);

        if (animateList) UiTween.SlideIn(group.gameObject, new Vector3(0f, -0.25f, 0f), 0.2f, 0f, false);
        else if (listSlide != 0f) UiTween.SlideIn(body.gameObject, new Vector3(0f, -listSlide, 0f), 0.18f);
    }

    private static GameObject DrawCard(Transform parent, OptionItem option, Vector3 position)
    {
        var enabled = option == null || option.GetBool();
        var roleColor = option is IRoleOptionItem role ? role.RoleColor : Accent;
        roleColor.a = 1f;
        var color = enabled && option != null ? Color.Lerp(Item, roleColor, 0.32f) : Item;

        var holder = UiKit.Node(parent, "CardHolder", position).transform;
        // 選択中は、後ろに分類の色の縁を出す
        if (ReferenceEquals(option, selected))
        {
            var outline = UiKit.Box(holder, "Outline", new Vector3(0f, 0f, 0.02f), new Vector2(1.34f, 0.57f), Accent, OrderItem - 1);
            if (animateDetail) UiTween.PopIn(outline.gameObject, 0.8f, 0.22f);
        }

        var target = option;
        var button = UiKit.Button(holder, "Card", Vector3.zero, new Vector2(1.28f, 0.51f), color, Color.Lerp(color, Color.white, 0.18f),
            null, 1f, OrderItem, (Action)(() =>
            {
                if (ReferenceEquals(selected, target) || closing) return;
                selected = target;
                detailScroll = 0;
                animateDetail = true;
                dirty = true;
            }), 0.06f);

        // 左端の帯は役職の色(無効なら薄くする)
        var stripe = enabled ? roleColor : Color.Lerp(roleColor, Item, 0.55f);
        UiKit.Box(button.transform, "Stripe", new Vector3(-0.56f, 0f, -0.01f), new Vector2(0.09f, 0.39f), stripe, OrderItem + 1);

        string label;
        if (option == null) label = $"<b>{GetString("OptionsUi.Common")}</b>";
        else if (option.GetBool())
        {
            var count = option.Children.FirstOrDefault(c => c.Name == "Maximum")?.GetString();
            label = $"<b>{option.GetName(true)}</b>\n<size=68%><color=#73f299>{option.GetString()}{(count == null ? "" : $" / {count}")}</color></size>";
        }
        else label = $"<color=#a7aec4>{option.GetName(true)}</color>";

        UiKit.Text(button.transform, label, new Vector3(0.05f, 0f, -0.02f), new Vector2(1.1f, 0.49f), 1.65f, OrderItem + 2);
        return holder.gameObject;
    }

    private static void DrawDetail()
    {
        var group = Group("Detail");
        UiKit.Box(group, "Panel", new Vector3(3.1f, 0f, 0f), new Vector2(3.8f, 5.6f), Panel, OrderPanel);
        var body = UiKit.Node(group, "Body", Vector3.zero).transform;

        var all = OptionsOf(tab);
        List<OptionItem> rows;
        string title, description;
        var color = Accent;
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
            title = selected.GetName(true);
            color = role.RoleColor;
            color.a = 1f;
            description = GetString($"{role.RoleId}InfoLong");
            if (!selected.GetBool()) description += $"\n<color=#ffcc66>{GetString("OptionsUi.EnableHint")}</color>";
        }

        // 見出しは役職の色の帯
        UiKit.Box(body, "TitleBand", new Vector3(3.1f, 2.45f, -0.05f), new Vector2(3.65f, 0.55f), Color.Lerp(Item, color, 0.45f), OrderItem - 1);
        UiKit.Box(body, "TitleLine", new Vector3(3.1f, 2.15f, -0.06f), new Vector2(3.4f, 0.045f), color, OrderItem);
        UiKit.Text(body, $"<b>{title}</b>", new Vector3(3.1f, 2.46f, -0.1f), new Vector2(3.45f, 0.45f), 2.7f, OrderItem);
        UiKit.Box(body, "DescriptionBack", new Vector3(3.1f, 1.45f, -0.04f), new Vector2(3.65f, 1.22f), Pill, OrderItem - 1);
        UiKit.Text(body, description, new Vector3(3.1f, 1.45f, -0.1f), new Vector2(3.45f, 1.08f), 1.5f, OrderItem,
            TextAlignmentOptions.TopLeft, true);
        DrawRows(body, rows.Select(o => RowOf(o, true)).ToList(), ref detailScroll, DetailRows, new Vector3(3.1f, -0.8f, 0f), 3.65f);

        if (animateDetail) UiTween.SlideIn(body.gameObject, new Vector3(0.35f, 0f, 0f), 0.24f);
    }

    /// <summary>一覧の 1 行。MOD の設定もバニラの設定も、この形にして並べる</summary>
    private sealed class Row
    {
        public object Key;
        public string Name;
        public string Path;
        public Func<string> Value;
        public Action<int> Change;
        public Action Jump;
        public Func<Color> ValueColor;
        public int Depth;
    }

    private static Row RowOf(OptionItem option, bool inDetail)
    {
        var depth = 0;
        for (var p = option.Parent; p != null; p = p.Parent) depth++;
        return new Row
        {
            Key = option,
            Name = inDetail && option is IRoleOptionItem ? GetString("OptionsUi.Chance") : option.GetName(),
            Value = option.GetString,
            Change = step => option.SetValue(option.CurrentValue + step),
            // 0(オフ・0%)は赤、オンは緑にして、ひと目で分かるようにする
            ValueColor = () => option.CurrentValue == 0 && option is BooleanOptionItem or IRoleOptionItem ? Muted
                : option is BooleanOptionItem ? On : Color.white,
            Depth = depth,
        };
    }

    /// <summary>「名前 ◀ 値 ▶」の行を並べる。center は表示する範囲の中心</summary>
    private static void DrawRows(Transform parent, List<Row> rows, ref int scroll, int visible, Vector3 center, float width)
    {
        scroll = Mathf.Clamp(scroll, 0, Mathf.Max(0, rows.Count - visible));
        var wide = width > 5f;
        var spacing = wide ? 0.47f : 0.46f;
        var top = center.y + (visible - 1) * spacing / 2f;
        var valueWidth = wide ? 1.6f : 0.85f;
        const float arrow = 0.36f;
        var rowWidth = width - 0.12f;

        for (var i = 0; i < visible && scroll + i < rows.Count; i++)
        {
            var row = rows[scroll + i];
            var y = top - i * spacing;

            var x = center.x - 0.04f;
            var back = (scroll + i) % 2 == 0 ? Item : ItemAlt;
            UiKit.Box(parent, "Row", new Vector3(x, y, -0.05f), new Vector2(rowWidth, spacing - 0.05f), back, OrderItem);
            // 見出しになる項目は左に分類の色、下の階層は線で示す
            if (row.Depth == 0)
                UiKit.Box(parent, "Mark", new Vector3(x - rowWidth / 2f + 0.07f, y, -0.06f), new Vector2(0.07f, spacing - 0.17f), Accent, OrderItem + 1);
            else
                UiKit.Box(parent, "Branch", new Vector3(x - rowWidth / 2f + row.Depth * 0.14f - 0.02f, y, -0.06f), new Vector2(0.035f, spacing - 0.17f), Hover, OrderItem + 1);

            var right = x + rowWidth / 2f;
            var nextX = right - arrow / 2f - 0.05f;
            var valueX = nextX - arrow / 2f - valueWidth / 2f;
            var prevX = valueX - valueWidth / 2f - arrow / 2f;
            var left = x - rowWidth / 2f + 0.17f + row.Depth * 0.14f;
            var nameWidth = prevX - arrow / 2f - left - 0.06f;

            var label = row.Path == null ? row.Name : $"<size=68%><color=#8a92ab>{row.Path}</color></size>\n{row.Name}";
            // 検索結果は、名前を押すとその設定のある場所へ移る
            if (row.Jump != null)
                UiKit.Button(parent, "Jump", new Vector3(left + nameWidth / 2f, y, -0.08f), new Vector2(nameWidth + 0.08f, spacing - 0.09f), back, Hover,
                    null, 1f, OrderItem + 1, row.Jump, 0f);
            UiKit.Text(parent, label, new Vector3(left + nameWidth / 2f, y, -0.1f), new Vector2(nameWidth, spacing - 0.06f), 1.65f,
                OrderItem + 2, TextAlignmentOptions.Left, true);

            UiKit.Box(parent, "ValueBack", new Vector3(valueX, y, -0.07f), new Vector2(valueWidth - 0.04f, spacing - 0.11f), Pill, OrderItem + 1);
            var value = UiKit.Text(parent, row.Value(), new Vector3(valueX, y, -0.1f), new Vector2(valueWidth - 0.06f, spacing - 0.08f), 1.7f, OrderItem + 2);
            value.color = row.ValueColor?.Invoke() ?? Color.white;
            if (row.Key.Equals(changed)) UiTween.PopIn(value.gameObject, 1.35f, 0.22f);

            var target = row;
            UiKit.Button(parent, "Prev", new Vector3(prevX, y, -0.1f), new Vector2(arrow, spacing - 0.11f), Hover, Accent, "<", 2f,
                OrderItem + 3, (Action)(() => Change(target, -1)), 0.14f);
            UiKit.Button(parent, "Next", new Vector3(nextX, y, -0.1f), new Vector2(arrow, spacing - 0.11f), Hover, Accent, ">", 2f,
                OrderItem + 3, (Action)(() => Change(target, 1)), 0.14f);
        }
        DrawScrollBar(parent, scroll, rows.Count, visible, center.x + width / 2f + 0.02f, top, top - (visible - 1) * spacing);
    }

    private static void DrawScrollBar(Transform parent, int scroll, int total, int visible, float x, float top, float bottom)
    {
        if (total <= visible) return;
        var height = top - bottom + 0.4f;
        var middle = (top + bottom) / 2f;
        UiKit.Box(parent, "ScrollTrack", new Vector3(x, middle, -0.08f), new Vector2(0.05f, height), Pill, OrderItem + 1);
        var size = Mathf.Max(0.25f, height * visible / total);
        var y = middle + (height - size) / 2f - (height - size) * scroll / (total - visible);
        UiKit.Box(parent, "ScrollThumb", new Vector3(x, y, -0.09f), new Vector2(0.07f, size), Accent, OrderItem + 2);
    }

    private static void Change(Row row, int direction)
    {
        if (closing) return;
        var shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        row.Change(direction * (shift ? 5 : 1));
        changed = row.Key;
        dirty = true;
    }
}

[HarmonyPatch(typeof(ModManager), nameof(ModManager.LateUpdate))]
internal static class OptionsUiUpdatePatch
{
    public static void Postfix()
    {
        OptionsUi.Update();
        // 動き(イージング)は、タイトル画面でも使うので、ここでまとめて進める
        UiTween.Update();
    }
}
