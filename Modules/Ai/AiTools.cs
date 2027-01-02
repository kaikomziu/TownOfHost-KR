using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Modules.OptionItems.Interfaces;
using TownOfHost.Roles.Core;
using UnityEngine;

namespace TownOfHost.Modules.Ai;

/// <summary>
/// [TOH-KR] AI が使える道具。すべてメインスレッドで実行される。
/// 使えるのは部屋主のロビー(開始前の画面)だけ。試合中の情報(だれがどの役職か)や、参加者の名前は渡さない。
/// </summary>
public static class AiTools
{
    public const string Instructions =
        "これは Among Us の MOD「TownOfHost-KR」のロビー(開始前の画面)につながる MCP サーバーです。" +
        "部屋主があなたに、役職の編成やゲーム設定を整えてほしいと頼んでいます。\n" +
        "進め方: 1) get_lobby_state で人数と今の設定を見る 2) list_roles で役職と今の編成を見る " +
        "3) set_roles / set_options / set_vanilla_settings で変える 4) 最後に say で、何をなぜそうしたかを短く部屋主に伝える。\n" +
        "人数に対してインポスター陣営や第三陣営が強すぎないようにする。役職は多いので、list_roles は team で絞って呼ぶ。" +
        "役職の count は配る最大人数、percent は出る確率(0〜100、10 刻み)。どちらかが 0 なら出ません。" +
        "変えた内容は undo_changes(または部屋主の画面の「元に戻す」)で戻せます。";

    /// <summary>AI が変える前の設定。null なら、まだ何も変えていない</summary>
    private static string backup;
    private static int backupPreset;
    private static float lastSayAll = -10f;

    public static bool CanUndo => backup != null;
    /// <summary>直近に AI がしたこと(部屋主の画面に出す)</summary>
    public static string LastAction { get; private set; } = "";

    public static bool Available => AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost && GameStates.IsLobby
        && PlayerControl.LocalPlayer != null;

    // ───────── 道具の一覧 ─────────

    private static JsonArray toolList;
    public static JsonArray ToolList => toolList ??= new JsonArray(
        Tool("get_lobby_state", "ロビーの状態(人数・マップ・バニラの主な設定・今出る設定の役職)を返します。最初に呼んでください。", "{}"),
        Tool("list_roles", "役職の一覧と今の編成を返します。",
            "{\"team\":{\"type\":\"string\",\"enum\":[\"impostor\",\"madmate\",\"crewmate\",\"neutral\",\"addon\"],\"description\":\"絞り込む分類\"}," +
            "\"enabled_only\":{\"type\":\"boolean\",\"description\":\"今出る設定の役職だけ\"}," +
            "\"include_info\":{\"type\":\"boolean\",\"description\":\"役職の説明も返す\"}," +
            "\"role\":{\"type\":\"string\",\"description\":\"役職名。指定すると、その役職の細かい設定も返す\"}}"),
        Tool("set_roles", "役職の人数と確率を変えます。",
            "{\"roles\":{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{\"role\":{\"type\":\"string\"},\"count\":{\"type\":\"integer\"},\"percent\":{\"type\":\"integer\"}},\"required\":[\"role\"]}}," +
            "\"disable_others\":{\"type\":\"boolean\",\"description\":\"指定しなかった役職を全部出なくする\"}}", "roles"),
        Tool("list_options", "役職の編成以外の MOD の設定を返します。",
            "{\"query\":{\"type\":\"string\",\"description\":\"名前に含む言葉で絞り込む\"}}"),
        Tool("set_options", "MOD の設定(役職ごとの設定も)を変えます。id は list_options や list_roles で分かります。",
            "{\"options\":{\"type\":\"array\",\"items\":{\"type\":\"object\",\"properties\":{\"id\":{\"type\":\"integer\"},\"value\":{\"description\":\"数値・true/false・選択肢の名前\"}},\"required\":[\"id\",\"value\"]}}}", "options"),
        Tool("set_vanilla_settings", "バニラのゲーム設定を変えます。指定した項目だけ変わります。",
            "{\"impostors\":{\"type\":\"integer\"},\"map\":{\"type\":\"string\",\"enum\":[\"skeld\",\"mira\",\"polus\",\"airship\",\"fungle\"]}," +
            "\"kill_cooldown\":{\"type\":\"number\"},\"kill_distance\":{\"type\":\"string\",\"enum\":[\"short\",\"medium\",\"long\"]}," +
            "\"player_speed\":{\"type\":\"number\"},\"crew_vision\":{\"type\":\"number\"},\"impostor_vision\":{\"type\":\"number\"}," +
            "\"emergency_meetings\":{\"type\":\"integer\"},\"emergency_cooldown\":{\"type\":\"integer\"},\"discussion_time\":{\"type\":\"integer\"},\"voting_time\":{\"type\":\"integer\"}," +
            "\"anonymous_votes\":{\"type\":\"boolean\"},\"confirm_ejects\":{\"type\":\"boolean\"},\"visual_tasks\":{\"type\":\"boolean\"}," +
            "\"common_tasks\":{\"type\":\"integer\"},\"long_tasks\":{\"type\":\"integer\"},\"short_tasks\":{\"type\":\"integer\"}}"),
        Tool("say", "部屋主に伝言します(部屋主の画面のチャットに出ます)。to_all を true にすると全員に送ります。",
            "{\"text\":{\"type\":\"string\"},\"to_all\":{\"type\":\"boolean\"}}", "text"),
        Tool("undo_changes", "AI が変える前の設定に戻します。", "{}"));

    private static JsonNode Tool(string name, string description, string properties, params string[] required)
    {
        var list = new JsonArray();
        foreach (var r in required) list.Add(r);
        return new JsonObject
        {
            ["name"] = name,
            ["description"] = description,
            ["inputSchema"] = new JsonObject { ["type"] = "object", ["properties"] = JsonNode.Parse(properties), ["required"] = list },
        };
    }

    // ───────── 呼び出し ─────────

    public static JsonNode Call(string name, JsonObject args)
    {
        if (!Available) throw new AiException("部屋主がロビー(開始前の画面)にいる時だけ使えます");
        switch (name)
        {
            case "get_lobby_state": return LobbyState();
            case "list_roles": return ListRoles(args);
            case "set_roles": return SetRoles(args);
            case "list_options": return ListOptions(args);
            case "set_options": return SetOptions(args);
            case "set_vanilla_settings": return SetVanilla(args);
            case "say": return Say(args);
            case "undo_changes":
                Undo();
                return "AI が変える前の設定に戻しました";
            default: throw new AiException($"{name} という道具はありません");
        }
    }

    private static readonly string[] Maps = { "skeld", "mira", "polus", "", "airship", "fungle" };
    private static readonly string[] Distances = { "short", "medium", "long" };

    private static NormalGameOptionsV12 Vanilla
    {
        get
        {
            if (GameOptionsManager.Instance.CurrentGameOptions.GameMode != GameModes.Normal)
                throw new AiException("かくれんぼの部屋では、この道具は使えません");
            return Main.NormalOptions;
        }
    }

    private static JsonNode LobbyState()
    {
        var o = Vanilla;
        var enabled = new JsonArray();
        foreach (var role in Options.CustomRoleSpawnChances.Keys)
            if (role.GetCount() > 0 && role.GetChance() > 0) enabled.Add(RoleSummary(role));
        return new JsonObject
        {
            ["players"] = Main.AllPlayerControls.Count(),
            ["preset"] = OptionItem.CurrentPreset + 1,
            ["vanilla"] = new JsonObject
            {
                ["impostors"] = o.NumImpostors,
                ["map"] = o.MapId < Maps.Length ? Maps[o.MapId] : o.MapId.ToString(),
                ["kill_cooldown"] = o.KillCooldown,
                ["kill_distance"] = Distances[Mathf.Clamp(o.KillDistance, 0, 2)],
                ["player_speed"] = o.PlayerSpeedMod,
                ["crew_vision"] = o.CrewLightMod,
                ["impostor_vision"] = o.ImpostorLightMod,
                ["emergency_meetings"] = o.NumEmergencyMeetings,
                ["emergency_cooldown"] = o.EmergencyCooldown,
                ["discussion_time"] = o.DiscussionTime,
                ["voting_time"] = o.VotingTime,
                ["anonymous_votes"] = o.AnonymousVotes,
                ["confirm_ejects"] = o.ConfirmImpostor,
                ["visual_tasks"] = o.VisualTasks,
                ["common_tasks"] = o.NumCommonTasks,
                ["long_tasks"] = o.NumLongTasks,
                ["short_tasks"] = o.NumShortTasks,
            },
            ["enabled_roles"] = enabled,
        };
    }

    private static string Category(CustomRoles role) => Options.CustomRoleSpawnChances[role].Tab switch
    {
        TabGroup.ImpostorRoles => "impostor",
        TabGroup.MadmateRoles => "madmate",
        TabGroup.CrewmateRoles => "crewmate",
        TabGroup.NeutralRoles => "neutral",
        TabGroup.Addons => "addon",
        _ => "other",
    };

    private static JsonObject RoleSummary(CustomRoles role) => new()
    {
        ["role"] = role.ToString(),
        ["name"] = Translator.GetString(role.ToString()),
        ["team"] = Category(role),
        ["count"] = role.GetCount(),
        ["percent"] = role.GetChance(),
    };

    private static CustomRoles FindRole(string name)
    {
        foreach (var role in Options.CustomRoleSpawnChances.Keys)
            if (string.Equals(role.ToString(), name, StringComparison.OrdinalIgnoreCase) || Translator.GetString(role.ToString()) == name)
                return role;
        throw new AiException($"役職「{name}」はありません(list_roles で確認してください)");
    }

    private static JsonNode ListRoles(JsonObject args)
    {
        var single = Str(args, "role");
        if (single != null)
        {
            var role = FindRole(single);
            var result = RoleSummary(role);
            result["info"] = Translator.GetString($"{role}InfoLong");
            var options = new JsonArray();
            foreach (var option in Descendants(Options.CustomRoleSpawnChances[role]))
                if (option != Options.CustomRoleCounts.GetValueOrDefault(role)) options.Add(OptionSummary(option));
            result["options"] = options;
            return result;
        }

        var team = Str(args, "team");
        var enabledOnly = Bool(args, "enabled_only") ?? false;
        var info = Bool(args, "include_info") ?? false;
        var list = new JsonArray();
        foreach (var role in Options.CustomRoleSpawnChances.Keys)
        {
            if (team != null && Category(role) != team) continue;
            if (enabledOnly && (role.GetCount() <= 0 || role.GetChance() <= 0)) continue;
            if (Options.CustomRoleSpawnChances[role].IsHiddenOn(Options.CurrentGameMode)) continue;
            var item = RoleSummary(role);
            if (info) item["info"] = Translator.GetString($"{role}Info");
            list.Add(item);
        }
        return list;
    }

    private static IEnumerable<OptionItem> Descendants(OptionItem parent)
    {
        foreach (var child in parent.Children)
        {
            yield return child;
            foreach (var grandChild in Descendants(child)) yield return grandChild;
        }
    }

    private static JsonObject OptionSummary(OptionItem option)
    {
        var item = new JsonObject
        {
            ["id"] = option.Id,
            ["name"] = option.GetName(true),
        };
        if (option.Parent != null && option.Parent is not IRoleOptionItem) item["parent"] = option.Parent.GetName(true);
        switch (option)
        {
            case BooleanOptionItem:
                item["value"] = option.GetValue() != 0;
                break;
            case StringOptionItem s:
                var choices = new JsonArray();
                foreach (var key in s.Selections) choices.Add(Translator.GetString(key));
                item["value"] = Translator.GetString(s.Selections[s.Rule.GetValueByIndex(s.CurrentValue)]);
                item["choices"] = choices;
                break;
            case IntegerOptionItem i:
                item["value"] = i.GetInt();
                item["range"] = $"{i.Rule.MinValue}〜{i.Rule.MaxValue}(刻み {i.Rule.Step})";
                break;
            case FloatOptionItem f:
                item["value"] = f.GetFloat();
                item["range"] = FormattableString.Invariant($"{f.Rule.MinValue}〜{f.Rule.MaxValue}(刻み {f.Rule.Step})");
                break;
            case PresetOptionItem:
                item["value"] = OptionItem.CurrentPreset + 1; // プリセットは部屋主が切り替える(戻しきれないため)
                break;
        }
        return item;
    }

    private static JsonNode ListOptions(JsonObject args)
    {
        var query = Str(args, "query");
        var list = new JsonArray();
        foreach (var option in OptionItem.MainOptions)
        {
            if (option.IsHiddenOn(Options.CurrentGameMode)) continue;
            if (query != null && !option.GetName(true).Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
            list.Add(OptionSummary(option));
        }
        return list;
    }

    // ───────── 変える ─────────

    private static void Remember()
    {
        if (backup != null) return;
        backup = OptionSerializer.GenerateOptionsString();
        backupPreset = OptionItem.CurrentPreset;
    }

    /// <summary>値を入れる。同期と保存は、まとめて後でする</summary>
    private static void Put(OptionItem option, int index) => option.SetValue(index, false, false);

    private static void Commit(string action)
    {
        OptionSaver.Save();
        OptionItem.SyncAllOptions();
        OptionsUi.Refresh();
        LastAction = action;
    }

    private static JsonNode SetRoles(JsonObject args)
    {
        if (args["roles"] is not JsonArray roles) throw new AiException("roles が必要です");
        // 途中で失敗して半端に変わらないように、先に全部読み取る
        var changes = new List<(CustomRoles role, int? count, int? percent)>();
        foreach (var node in roles)
        {
            if (node is not JsonObject item) throw new AiException("roles の中身はオブジェクトにしてください");
            changes.Add((FindRole(Str(item, "role") ?? ""), Int(item, "count"), Int(item, "percent")));
        }
        Remember();

        if (Bool(args, "disable_others") ?? false)
        {
            var keep = changes.Select(c => c.role).ToHashSet();
            foreach (var (role, option) in Options.CustomRoleSpawnChances)
                if (!keep.Contains(role) && option.CurrentValue != 0) Put(option, 0);
        }

        var result = new JsonArray();
        foreach (var (role, count, percent) in changes)
        {
            var spawn = (IntegerOptionItem)Options.CustomRoleSpawnChances[role];
            var number = (IntegerOptionItem)Options.CustomRoleCounts[role];
            if (count is 0) Put(spawn, 0);
            else
            {
                if (count is int c)
                    Put(number, number.Rule.GetNearestIndex(Mathf.Clamp(c, number.Rule.MinValue, number.Rule.MaxValue)));
                // 確率の指定が無く、今 0% なら 100% にする
                var chance = percent ?? (spawn.GetInt() == 0 ? 100 : spawn.GetInt());
                Put(spawn, spawn.Rule.GetNearestIndex(Mathf.Clamp(chance, 0, 100)));
            }
            result.Add(RoleSummary(role));
        }
        Commit($"役職を {changes.Count} 件変えました");
        return new JsonObject { ["changed"] = result };
    }

    private static int IndexFor(OptionItem option, JsonNode value)
    {
        var name = option.GetName(true);
        var text = value?.ToString() ?? "";
        double Number() => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)
            ? d : throw new AiException($"{name}: 数値を指定してください");
        switch (option)
        {
            case BooleanOptionItem:
                return text switch { "true" or "1" => 1, "false" or "0" => 0, _ => throw new AiException($"{name}: true か false を指定してください") };
            case StringOptionItem s:
                for (var i = 0; i < s.Selections.Length; i++)
                    if (s.Selections[i] == text || Translator.GetString(s.Selections[i]) == text) return i;
                throw new AiException($"{name}: 選択肢は {string.Join(" / ", s.Selections.Select(k => Translator.GetString(k)))} です");
            case IntegerOptionItem n:
                var whole = Number();
                if (whole < n.Rule.MinValue || whole > n.Rule.MaxValue) throw new AiException($"{name}: {n.Rule.MinValue}〜{n.Rule.MaxValue} の値にしてください");
                return n.Rule.GetNearestIndex((int)Math.Round(whole));
            case FloatOptionItem f:
                var real = (float)Number();
                if (real < f.Rule.MinValue || real > f.Rule.MaxValue) throw new AiException(FormattableString.Invariant($"{name}: {f.Rule.MinValue}〜{f.Rule.MaxValue} の値にしてください"));
                return f.Rule.GetNearestIndex(real);
            default: throw new AiException($"{name}: この設定は変えられません");
        }
    }

    private static JsonNode SetOptions(JsonObject args)
    {
        if (args["options"] is not JsonArray options) throw new AiException("options が必要です");
        var changes = new List<(OptionItem option, int index)>();
        foreach (var node in options)
        {
            if (node is not JsonObject item || Int(item, "id") is not int id) throw new AiException("id と value を指定してください");
            var option = OptionItem.AllOptions.FirstOrDefault(o => o.Id == id) ?? throw new AiException($"id {id} の設定はありません");
            changes.Add((option, IndexFor(option, item["value"])));
        }
        Remember();
        var result = new JsonArray();
        foreach (var (option, index) in changes)
        {
            Put(option, index);
            result.Add(OptionSummary(option));
        }
        Commit($"設定を {changes.Count} 件変えました");
        return new JsonObject { ["changed"] = result };
    }

    private static JsonNode SetVanilla(JsonObject args)
    {
        var o = Vanilla;
        int? Range(string key, int min, int max) => Int(args, key) is int v ? Math.Clamp(v, min, max) : null;
        float? RangeF(string key, float min, float max) => Num(args, key) is double v ? Mathf.Clamp((float)v, min, max) : null;

        var map = Str(args, "map");
        var mapId = map == null ? -1 : Array.IndexOf(Maps, map);
        if (map != null && mapId < 0) throw new AiException("map は skeld / mira / polus / airship / fungle のどれかです");
        var distance = Str(args, "kill_distance");
        var distanceId = distance == null ? -1 : Array.IndexOf(Distances, distance);
        if (distance != null && distanceId < 0) throw new AiException("kill_distance は short / medium / long のどれかです");
        Remember();

        if (mapId >= 0) o.MapId = (byte)mapId;
        if (distanceId >= 0) o.KillDistance = distanceId;
        if (Range("impostors", 1, 3) is int impostors) o.NumImpostors = impostors;
        if (RangeF("kill_cooldown", 2.5f, 180f) is float cooldown) o.KillCooldown = cooldown;
        if (RangeF("player_speed", 0.25f, 3f) is float speed) o.PlayerSpeedMod = speed;
        if (RangeF("crew_vision", 0.25f, 5f) is float crew) o.CrewLightMod = crew;
        if (RangeF("impostor_vision", 0.25f, 5f) is float vision) o.ImpostorLightMod = vision;
        if (Range("emergency_meetings", 0, 15) is int meetings) o.NumEmergencyMeetings = meetings;
        if (Range("emergency_cooldown", 0, 60) is int wait) o.EmergencyCooldown = wait;
        if (Range("discussion_time", 0, 300) is int discussion) o.DiscussionTime = discussion;
        if (Range("voting_time", 0, 300) is int voting) o.VotingTime = voting;
        if (Bool(args, "anonymous_votes") is bool anonymous) o.AnonymousVotes = anonymous;
        if (Bool(args, "confirm_ejects") is bool confirm) o.ConfirmImpostor = confirm;
        if (Bool(args, "visual_tasks") is bool visual) o.VisualTasks = visual;
        if (Range("common_tasks", 0, 4) is int common) o.NumCommonTasks = common;
        if (Range("long_tasks", 0, 15) is int longTasks) o.NumLongTasks = longTasks;
        if (Range("short_tasks", 0, 23) is int shortTasks) o.NumShortTasks = shortTasks;

        GameManager.Instance.LogicOptions.SetGameOptions(GameOptionsManager.Instance.CurrentGameOptions);
        GameManager.Instance.LogicOptions.SyncOptions();
        LastAction = "バニラの設定を変えました";
        return LobbyState()["vanilla"];
    }

    private static JsonNode Say(JsonObject args)
    {
        var text = Str(args, "text");
        if (string.IsNullOrWhiteSpace(text)) throw new AiException("text が必要です");
        if (text.Length > 500) text = text[..500];
        // タグを打ち消して、AI の文だと分かる題を付ける
        text = text.Replace('<', '＜').Replace('>', '＞');
        var toAll = Bool(args, "to_all") ?? false;
        if (toAll)
        {
            if (Time.time >= lastSayAll && Time.time - lastSayAll < 5f) throw new AiException("全員への送信は、5 秒あけてください");
            lastSayAll = Time.time;
        }
        Utils.SendMessage(text, toAll ? byte.MaxValue : PlayerControl.LocalPlayer.PlayerId, Translator.GetString("AiSayTitle"));
        return "伝えました";
    }

    public static void Undo()
    {
        if (backup == null) throw new AiException("戻すものがありません");
        if (!Available) throw new AiException("ロビーでだけ戻せます");
        OptionItem.SwitchPreset(backupPreset);
        OptionSerializer.LoadOptionsString(backup);
        backup = null;
        Commit("AI が変える前に戻しました");
    }

    // ───────── 引数の読み取り ─────────

    private static string Str(JsonObject args, string key) => args[key] is JsonValue v && v.TryGetValue(out string s) ? s : null;
    private static int? Int(JsonObject args, string key) => args[key] is JsonValue v && v.TryGetValue(out int i) ? i : null;
    private static double? Num(JsonObject args, string key) => args[key] is JsonValue v && v.TryGetValue(out double d) ? d : null;
    private static bool? Bool(JsonObject args, string key) => args[key] is JsonValue v && v.TryGetValue(out bool b) ? b : null;
}
