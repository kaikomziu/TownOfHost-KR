using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using AmongUs.GameOptions;
using TMPro;
using TownOfHost.Modules.OptionItems.Interfaces;
using TownOfHost.Templates;
using UnityEngine;
using static TownOfHost.Translator;

namespace TownOfHost;

/// <summary>設定画面のうち、プリセット・ゲーム設定(バニラ)・検索のページ</summary>
public static partial class OptionsUi
{
    // ───── ゲーム設定(バニラ) ─────

    private static IGameOptions GameOptions => GameOptionsManager.Instance.CurrentGameOptions;

    /// <summary>バニラの設定を変えたあと、保存して全員に送る</summary>
    private static void SyncGameOptions()
    {
        var options = GameOptions;
        GameOptionsManager.Instance.GameHostOptions = options;
        PlayerControl.LocalPlayer.RpcSyncSettings(GameOptionsManager.Instance.gameOptionsFactory.ToBytes(options, AprilFoolsMode.IsAprilFoolsModeToggledOn));
        GameOptionsManager.Instance.SaveNormalHostOptions();
    }

    private static Row GameRow(string key, Func<string> value, Action<int> change, Func<Color> color = null) => new()
    {
        Key = key,
        Name = GetString(key),
        Value = value,
        ValueColor = color,
        Change = step =>
        {
            change(step);
            GameOptions.SetBool(BoolOptionNames.IsDefaults, false);
            SyncGameOptions();
        },
    };

    private static Row Number(string key, FloatOptionNames name, float unit, float min, float max, string format) => GameRow(key,
        () => string.Format(format, GameOptions.GetFloat(name).ToString("0.##")),
        step => GameOptions.SetFloat(name, Mathf.Clamp(GameOptions.GetFloat(name) + step * unit, min, max)));

    private static Row Count(string key, Int32OptionNames name, int unit, int min, int max, string format) => GameRow(key,
        () => string.Format(format, GameOptions.GetInt(name)),
        step => GameOptions.SetInt(name, Mathf.Clamp(GameOptions.GetInt(name) + step * unit, min, max)));

    private static Row Choice(string key, Int32OptionNames name, params string[] labels) => GameRow(key,
        () => GetString(labels[Mathf.Clamp(GameOptions.GetInt(name), 0, labels.Length - 1)]),
        step => GameOptions.SetInt(name, ((GameOptions.GetInt(name) + step) % labels.Length + labels.Length) % labels.Length));

    private static Row Toggle(string key, BoolOptionNames name) => GameRow(key,
        () => GetString(GameOptions.GetBool(name) ? "ColoredOn" : "ColoredOff"),
        _ => GameOptions.SetBool(name, !GameOptions.GetBool(name)));

    private static List<Row> GameRows()
    {
        if (GameOptions.GameMode != GameModes.Normal) return new();

        // 3 番(逆さまの Skeld)は選ばない
        int[] maps = { 0, 1, 2, 4, 5 };
        var mapNames = new Dictionary<int, string> { [0] = "The Skeld", [1] = "MIRA HQ", [2] = "Polus", [4] = "The Airship", [5] = "The Fungle" };
        return new()
        {
            GameRow("Vanilla.Map",
                () => mapNames.TryGetValue(GameOptions.GetByte(ByteOptionNames.MapId), out var name) ? name : "?",
                step =>
                {
                    var index = Math.Max(0, Array.IndexOf(maps, GameOptions.GetByte(ByteOptionNames.MapId)));
                    index = ((index + Math.Sign(step)) % maps.Length + maps.Length) % maps.Length;
                    GameOptions.SetByte(ByteOptionNames.MapId, (byte)maps[index]);
                }),
            Count("Vanilla.Impostors", Int32OptionNames.NumImpostors, 1, DebugModeManager.IsDebugMode ? 0 : 1, 3, "{0}"),
            Number("Vanilla.KillCooldown", FloatOptionNames.KillCooldown, 2.5f, 2.5f, 180f, "{0}s"),
            Number("Vanilla.ImpostorLight", FloatOptionNames.ImpostorLightMod, 0.25f, 0.25f, 5f, "{0}x"),
            Number("Vanilla.CrewLight", FloatOptionNames.CrewLightMod, 0.25f, 0.25f, 5f, "{0}x"),
            Number("Vanilla.Speed", FloatOptionNames.PlayerSpeedMod, 0.25f, 0.5f, 3f, "{0}x"),
            Choice("Vanilla.KillDistance", Int32OptionNames.KillDistance, "Vanilla.Short", "Vanilla.Medium", "Vanilla.Long"),
            Count("Vanilla.CommonTasks", Int32OptionNames.NumCommonTasks, 1, 0, 99, "{0}"),
            Count("Vanilla.LongTasks", Int32OptionNames.NumLongTasks, 1, 0, 99, "{0}"),
            Count("Vanilla.ShortTasks", Int32OptionNames.NumShortTasks, 1, 0, 99, "{0}"),
            Count("Vanilla.Meetings", Int32OptionNames.NumEmergencyMeetings, 1, 0, 9, "{0}"),
            Count("Vanilla.MeetingCooldown", Int32OptionNames.EmergencyCooldown, 5, 0, 60, "{0}s"),
            Count("Vanilla.Discussion", Int32OptionNames.DiscussionTime, 15, 0, 120, "{0}s"),
            Count("Vanilla.Voting", Int32OptionNames.VotingTime, 15, 0, 300, "{0}s"),
            Toggle("Vanilla.Anonymous", BoolOptionNames.AnonymousVotes),
            Toggle("Vanilla.Confirm", BoolOptionNames.ConfirmImpostor),
            Toggle("Vanilla.Visual", BoolOptionNames.VisualTasks),
            Choice("Vanilla.TaskBar", Int32OptionNames.TaskBarMode, "Vanilla.Always", "Vanilla.InMeeting", "Vanilla.Never"),
        };
    }

    // ───── プリセット ─────

    private static string PresetName(int index)
    {
        var entry = index switch { 0 => Main.Preset1, 1 => Main.Preset2, 2 => Main.Preset3, 3 => Main.Preset4, 4 => Main.Preset5, _ => Main.Preset6 };
        return entry.Value == (string)entry.DefaultValue ? GetString($"Preset_{index + 1}") : entry.Value;
    }

    private static void DrawPresets()
    {
        var (group, body) = WidePage(GetString("OptionsUi.Presets"), null);
        UiKit.Text(body, GetString("OptionsUi.ModPreset"), new Vector3(1.05f, 1.75f, -0.1f), new Vector2(7.4f, 0.4f), 2f, OrderItem,
            TextAlignmentOptions.Left);

        var preset = OptionItem.AllOptions.First(o => o is PresetOptionItem);
        for (var i = 0; i < OptionItem.NumPresets; i++)
        {
            var index = i;
            var current = OptionItem.CurrentPreset == i;
            var color = current ? Color.Lerp(Item, Accent, 0.45f) : Item;
            var label = $"<b>{PresetName(i)}</b>\n<size=65%><color=#73f299>{(current ? GetString("OptionsUi.InUse") : " ")}</color></size>";
            var card = UiKit.Button(body, "Preset", new Vector3(-2.05f + i * 1.24f, 0.95f, -0.1f), new Vector2(1.18f, 0.95f), color,
                Color.Lerp(color, Color.white, 0.18f), label, 1.9f, OrderItem, (Action)(() =>
                {
                    if (closing) return;
                    preset.SetValue(index);
                    dirty = true;
                }));
            if (animateList) UiTween.PopIn(card.gameObject, 0.7f, 0.3f, i * 0.05f);
        }

        if (GameOptions.GameMode == GameModes.Normal)
            UiKit.Button(body, "Recommended", new Vector3(1.05f, -0.45f, -0.1f), new Vector2(4.2f, 0.55f), Item, Hover,
                GetString("OptionsUi.Recommended"), 2f, OrderItem, (Action)(() =>
                {
                    if (closing) return;
                    Main.NormalOptions.SetRecommendations(GameData.Instance.PlayerCount, GameStates.IsOnlineGame, RulesPresets.Standard);
                    SyncGameOptions();
                    SelectPage(Page.Game);
                }));
        // カードが自分でフェードするので、全体は位置だけ動かす
        if (animateList) UiTween.SlideIn(group.gameObject, new Vector3(0.45f, 0f, 0f), 0.25f, 0f, false);
    }

    // ───── 検索 ─────

    private static void ReadKeyboard()
    {
        var before = query;
        foreach (var c in Input.inputString)
        {
            if (c == '\b') { if (query.Length > 0) query = query[..^1]; }
            else if (!char.IsControl(c) && query.Length < 30) query += c;
        }
        if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && Input.GetKeyDown(KeyCode.V))
        {
            var pasted = (query + GUIUtility.systemCopyBuffer).Replace("\n", "").Replace("\r", "");
            query = pasted.Length > 30 ? pasted[..30] : pasted;
        }
        var typing = Input.compositionString ?? "";
        if (before == query && typing == composition) return;
        if (before != query) listScroll = 0;
        composition = typing;
        dirty = true;
    }

    /// <summary>大文字小文字・ひらがなカタカナの違いを気にせず比べられる形にする</summary>
    private static string Normalize(string text)
    {
        var builder = new StringBuilder();
        foreach (var c in Regex.Replace(text ?? "", "<[^>]*>", "").Normalize(NormalizationForm.FormKC).ToLowerInvariant())
        {
            if (c is >= 'ァ' and <= 'ヶ') builder.Append((char)(c - 0x60));
            else if (!char.IsWhiteSpace(c)) builder.Append(c);
        }
        return builder.ToString();
    }

    private static List<Row> SearchRows(string word)
    {
        var rows = new List<Row>();
        bool Hit(string text) => Normalize(text).Contains(word);

        foreach (var row in GameRows().Where(r => Hit(r.Name)))
        {
            row.Path = GetString("OptionsUi.Game");
            row.Jump = () => SelectPage(Page.Game);
            rows.Add(row);
        }

        foreach (var (target, key, _) in Tabs.Where(t => t.Page >= Page.Main))
        {
            var group = target switch
            {
                Page.Impostor => TabGroup.ImpostorRoles,
                Page.Madmate => TabGroup.MadmateRoles,
                Page.Crewmate => TabGroup.CrewmateRoles,
                Page.Neutral => TabGroup.NeutralRoles,
                Page.Addons => TabGroup.Addons,
                _ => TabGroup.MainSettings,
            };
            var shown = OptionsOf(group).Where(IsShown).ToList();
            foreach (var option in shown)
            {
                var top = TopOf(option);
                var isRole = top is IRoleOptionItem;
                // 役職名(日本語・英語)が合えば、その役職の設定をまとめて出す
                var roleHit = isRole && (Hit(top.GetName(true)) || Hit(((IRoleOptionItem)top).RoleId.ToString()));
                if (!roleHit && !Hit(option.GetName(true))) continue;

                var row = RowOf(option, false);
                row.Depth = 0;
                row.Path = GetString(key) + (option.Parent == null ? "" : $" › {top.GetName(true)}");
                var jumpPage = target;
                var jumpTo = option;
                row.Jump = () => JumpTo(jumpPage, jumpTo);
                rows.Add(row);
            }
        }
        return rows;
    }

    private static void JumpTo(Page target, OptionItem option)
    {
        SelectPage(target);
        onlyEnabled = false;
        var top = TopOf(option);
        if (target == Page.Main)
        {
            listScroll = Math.Max(0, OptionsOf(TabGroup.MainSettings).Where(IsShown).ToList().IndexOf(option));
            return;
        }
        selected = top is IRoleOptionItem ? top : null;
        // 選んだ役職のカードが見える所まで送る
        var cards = OptionsOf(tab).Where(o => o is IRoleOptionItem && IsShown(o)).ToList();
        listScroll = selected == null ? 0 : Math.Max(0, (cards.IndexOf(selected) + 1) / Columns - 2);
    }

    private static void DrawSearch()
    {
        var word = Normalize(query + composition);
        var rows = word.Length == 0 ? new List<Row>() : SearchRows(word);
        var note = word.Length == 0 ? null : string.Format(GetString("OptionsUi.SearchCount"), rows.Count);
        var (group, body) = WidePage(GetString("OptionsUi.Search"), note);

        UiKit.Box(group, "Field", new Vector3(1.05f, 1.86f, -0.05f), new Vector2(7.6f, 0.55f), Pill, OrderItem);
        UiKit.Box(group, "FieldLine", new Vector3(1.05f, 1.59f, -0.06f), new Vector2(7.4f, 0.035f), Accent, OrderItem + 1);
        var shown = query.Length + composition.Length == 0
            ? $"<color=#6d7590>{GetString("OptionsUi.SearchHint")}</color>"
            : $"<noparse>{query}</noparse><u><noparse>{composition}</noparse></u><color=#b9a0ff>|</color>";
        UiKit.Text(group, shown, new Vector3(1.05f, 1.86f, -0.1f), new Vector2(7.2f, 0.45f), 2.3f, OrderItem + 2, TextAlignmentOptions.Left);

        if (rows.Count == 0 && word.Length > 0)
            UiKit.Text(body, $"<color=#8a92ab>{GetString("OptionsUi.SearchEmpty")}</color>", new Vector3(1.05f, 0.3f, -0.1f), new Vector2(6f, 0.5f), 2.2f, OrderItem);
        DrawRows(body, rows, ref listScroll, WideRows - 2, new Vector3(1.05f, -0.6f, 0f), 7.7f);
        AnimateWide(group, body);
    }
}
