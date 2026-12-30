using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.Translator;

namespace TownOfHost;

/// <summary>
/// [TOH-KR] 追加のチャットコマンド。どれもホスト側で処理するので、MOD の無い人も使える。
/// Everyone は誰でも打てるもの、HostOnly は部屋主の発言からだけ呼ぶこと。
/// </summary>
public static class ExtraCommands
{
    private const string Title = "<b><color=#1a8cff>【コマンド】</color></b>";
    private static readonly string RulePath = Main.DataDirectory + "/rule.txt";
    private static readonly string[] Colors =
        { "赤", "青", "緑", "ピンク", "オレンジ", "黄", "黒", "白", "紫", "茶", "水色", "黄緑", "栗", "バラ", "バナナ", "灰", "タン", "サンゴ" };

    private static bool allowName; // 部屋主が「/name on」にした時だけ、名前を変えられる
    private static readonly Dictionary<byte, float> lastUsed = new();

    private static void Reply(PlayerControl player, string text) => Utils.SendMessage(text, player.PlayerId, Title);
    private static void Announce(string text) => Utils.SendMessage(text, byte.MaxValue, Title);

    /// <summary>連打を防ぐ</summary>
    private static bool TooFast(PlayerControl player, float interval)
    {
        if (lastUsed.TryGetValue(player.PlayerId, out var time) && Time.time >= time && Time.time - time < interval) return true;
        lastUsed[player.PlayerId] = Time.time;
        return false;
    }

    private static string ColorName(int id) => id >= 0 && id < Colors.Length ? Colors[id] : "?";

    /// <summary>誰でも使えるコマンド。扱ったら true</summary>
    public static bool Everyone(PlayerControl player, string[] args)
    {
        switch (args[0])
        {
            case "/id":
                Reply(player, string.Join("\n", Main.AllPlayerControls.OrderBy(p => p.PlayerId)
                    .Select(p => $"{p.PlayerId}: {ColorName(p.Data.DefaultOutfit.ColorId)} {p.Data.PlayerName}")));
                return true;
            case "/site":
                if (player == PlayerControl.LocalPlayer && args.Length > 1 && args[1] is "on" or "off")
                {
                    RecordsSite.SetEnabled(args[1] == "on");
                    Announce(args[1] == "on"
                        ? $"この部屋の成績を、実績サイトに載せます(名前とフレンドコードを送ります)\n{RecordsSite.Address}"
                        : "この部屋の成績は、実績サイトに送りません");
                }
                else Reply(player, RecordsSite.Enabled
                    ? $"実績サイト: {RecordsSite.Address}\nフレンドコードを入れると自分の記録が見られます"
                    : "この部屋は、実績サイトに成績を送っていません");
                return true;
            case "/title":
                Titles.Command(player, args);
                return true;
            case "/death":
                Death(player);
                return true;
            case "/color":
                ChangeColor(player, args);
                return true;
            case "/name":
                ChangeName(player, args);
                return true;
            case "/tpin":
            case "/tpout":
                if (!GameStates.IsLobby) Reply(player, $"{args[0]} はロビーで使えます");
                else if (!TooFast(player, 2f))
                    player.RpcSnapToForced(args[0] == "/tpin" ? new Vector2(-0.2f, 1.3f) : new Vector2(0.1f, 3.8f));
                return true;
            case "/dice":
                // 死んだ人の発言が生きている人に届かないように、試合中の死者は使えない
                if (GameStates.IsInGame && !player.IsAlive()) Reply(player, "死んだ後は、試合中にサイコロを振れません");
                else if (!TooFast(player, 5f))
                    Announce($"{player.Data.PlayerName} のサイコロ: {IRandom.Instance.Next(6) + 1}");
                return true;
            default:
                return false;
        }
    }

    private static void Death(PlayerControl player)
    {
        if (!GameStates.IsInGame || player.IsAlive())
        {
            Reply(player, "/death は、試合中に死んだ後で使えます");
            return;
        }
        var state = PlayerState.GetByPlayerId(player.PlayerId);
        var text = $"死因: {GetString($"DeathReason.{state.DeathReason}")}";
        var killer = Utils.GetPlayerById(state.GetRealKiller());
        if (killer != null && killer != player)
            text += $"\n相手: {Main.AllPlayerNames.GetValueOrDefault(killer.PlayerId, killer.Data.PlayerName)}({GetString(killer.GetCustomRole().ToString())})";
        Reply(player, text);
    }

    private static void ChangeColor(PlayerControl player, string[] args)
    {
        if (!GameStates.IsLobby) { Reply(player, "/color はロビーで使えます"); return; }
        var word = args.Length > 1 ? args[1] : "";
        var color = Guesser.FindColor(word);
        if (color < 0 && int.TryParse(word, out var number) && number >= 0 && number < Colors.Length) color = number;
        if (color < 0) { Reply(player, "使い方: /color 色\n" + string.Join("、", Colors)); return; }
        if (Main.AllPlayerControls.Any(p => p != player && p.Data.DefaultOutfit.ColorId == color))
        {
            Reply(player, $"{ColorName(color)} はほかの人が使っています");
            return;
        }
        if (!TooFast(player, 2f)) player.RpcSetColor((byte)color);
    }

    private static void ChangeName(PlayerControl player, string[] args)
    {
        if (!GameStates.IsLobby) { Reply(player, "/name はロビーで使えます"); return; }
        if (player.PlayerId == PlayerControl.LocalPlayer.PlayerId) { Reply(player, "部屋主は /r で名前を変えてください"); return; }
        if (!allowName) { Reply(player, "この部屋では、部屋主が許可していないので名前を変えられません"); return; }
        var name = string.Join(" ", args.Skip(1)).RemoveHtmlTags().Replace("<", "").Replace(">", "").Replace("\n", "").Trim();
        if (name.Length is < 1 or > 10) { Reply(player, "使い方: /name 名前(10 文字まで)"); return; }
        if (Main.AllPlayerControls.Any(p => p != player && p.Data.PlayerName == name)) { Reply(player, "同じ名前の人がいます"); return; }
        if (!TooFast(player, 3f)) player.RpcSetName(name);
    }

    /// <summary>部屋主だけのコマンド。扱ったら true</summary>
    public static bool HostOnly(string[] args)
    {
        var host = PlayerControl.LocalPlayer;
        switch (args[0])
        {
            case "/name" when args.Length == 2 && args[1] is "on" or "off":
                allowName = args[1] == "on";
                Announce(allowName ? "ロビーで /name 名前 が使えるようになりました" : "/name を使えなくしました");
                return true;
            case "/end":
                if (!GameStates.IsInGame) Reply(host, "/end は試合中に使えます");
                else
                {
                    CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Draw);
                    GameManager.Instance.LogicFlow.CheckEndCriteria();
                }
                return true;
            case "/mt":
                if (GameStates.IsMeeting) MeetingHud.Instance.RpcClose();
                else if (!GameStates.IsInGame) Reply(host, "/mt は試合中に使えます");
                else host.NoCheckStartMeeting(null);
                return true;
            case "/kick":
            case "/ban":
                Remove(args);
                return true;
            case "/rule":
                Announce(Rule());
                return true;
            default:
                return false;
        }
    }

    private static void Remove(string[] args)
    {
        var host = PlayerControl.LocalPlayer;
        var error = $"使い方: {args[0]} ID(/id で確認できます)";
        var target = args.Length > 1 ? Guesser.FindTarget(args[1], out error) : null;
        if (target == null) { Reply(host, error); return; }
        if (target == host) { Reply(host, "自分は指定できません"); return; }
        var client = target.GetClient();
        if (client == null) { Reply(host, "その人は追い出せません"); return; }
        var ban = args[0] == "/ban";
        if (ban) BanManager.AddBanPlayer(client);
        AmongUsClient.Instance.KickPlayer(client.Id, ban);
        Announce($"{client.PlayerName} を{(ban ? "BAN しました" : "追い出しました")}");
    }

    [PluginModuleInitializer]
    public static void CreateRuleFile()
    {
        try
        {
            if (File.Exists(RulePath)) return;
            Directory.CreateDirectory(Main.DataDirectory);
            File.WriteAllText(RulePath, "# /rule で全員に表示する部屋のルールを、この下の行に書いて保存してください(# で始まる行は表示されません)\r\n");
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "ExtraCommands");
        }
    }

    private static string Rule()
    {
        try
        {
            CreateRuleFile();
            var text = string.Join("\n", File.ReadAllLines(RulePath).Where(line => !line.TrimStart().StartsWith("#"))).Trim();
            if (text != "") return text;
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "ExtraCommands");
        }
        return "部屋のルールはまだ書かれていません(TOHKR_DATA/rule.txt)";
    }
}
