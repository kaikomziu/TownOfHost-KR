using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TownOfHost.Attributes;
using TownOfHost.Modules;
using UnityEngine;

namespace TownOfHost;

/// <summary>
/// [TOH-KR] モデレーター。部屋主がフレンドコードで任命した人が、チャットで部屋の管理を手伝える。
/// 任命は TOHKR_DATA/moderators.txt に保存する(1 行に 1 人)。
/// </summary>
public static class Moderators
{
    private const string Title = "<b><color=#ff8c00>【モデレーター】</color></b>";
    private static readonly string FilePath = Main.DataDirectory + "/moderators.txt";
    private static readonly Dictionary<byte, float> lastUsed = new();

    [PluginModuleInitializer]
    public static void CreateIfNotExists()
    {
        try
        {
            if (File.Exists(FilePath)) return;
            Directory.CreateDirectory(Main.DataDirectory);
            File.WriteAllText(FilePath, "# モデレーターのフレンドコードを、1 行に 1 人書く(例: name#1234)。# で始まる行は読まない\r\n", new UTF8Encoding(false));
        }
        catch (Exception ex) { Logger.Exception(ex, "Moderators"); }
    }

    private static List<string> Lines()
    {
        try
        {
            CreateIfNotExists();
            return File.ReadAllLines(FilePath, Encoding.UTF8).ToList();
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "Moderators");
            return new();
        }
    }

    // 「コード 名前」の形でもよいので、先頭の区切りまでをコードとして読む
    private static string CodeOf(string line)
    {
        line = line.Trim();
        if (line.Length == 0 || line[0] == '#') return "";
        return line.Split(' ', '\t', ',', '　')[0];
    }

    private static bool Contains(string code)
        => !string.IsNullOrEmpty(code) && Lines().Any(x => CodeOf(x).Equals(code, StringComparison.OrdinalIgnoreCase));

    public static bool IsModerator(PlayerControl player) => player != null && Contains(player.Data.FriendCode);

    private static void Reply(PlayerControl player, string text) => Utils.SendMessage(text, player.PlayerId, Title);
    private static void Announce(string text) => Utils.SendMessage(text, byte.MaxValue, Title);
    private static string NameOf(PlayerControl player) => player.GetClient()?.PlayerName ?? player.Data.PlayerName;

    /// <summary>部屋主の /mod add ID・del ID・list</summary>
    public static void HostCommand(string[] args)
    {
        var host = PlayerControl.LocalPlayer;
        var action = args.Length > 1 ? args[1] : "list";
        if (action == "list")
        {
            var names = Lines().Where(x => CodeOf(x).Length > 0).ToArray();
            Reply(host, names.Length == 0 ? "モデレーターはいません\n/mod add ID で任命します(ID は /id)" : "モデレーター:\n" + string.Join("\n", names));
            return;
        }
        if (action is not ("add" or "del") || args.Length < 3) { Reply(host, "使い方: /mod add ID・/mod del ID・/mod list"); return; }

        var target = Guesser.FindTarget(args[2], out var error);
        if (target == null) { Reply(host, error); return; }
        var code = target.Data.FriendCode;
        if (target == host || string.IsNullOrEmpty(code)) { Reply(host, "その人は任命できません(自分、またはフレンドコードが無い人)"); return; }
        var lines = Lines();
        var had = Contains(code);
        lines.RemoveAll(x => CodeOf(x).Equals(code, StringComparison.OrdinalIgnoreCase));
        if (action == "add") lines.Add($"{code} {NameOf(target)}");
        try { File.WriteAllLines(FilePath, lines, new UTF8Encoding(false)); }
        catch (Exception ex) { Logger.Exception(ex, "Moderators"); Reply(host, "保存できませんでした"); return; }

        if (action == "add") Announce($"{NameOf(target)} をモデレーターにしました\nモデレーターは /mod でできることを確認できます");
        else Reply(host, had ? $"{NameOf(target)} をモデレーターから外しました" : $"{NameOf(target)} はモデレーターではありません");
    }

    /// <summary>部屋主以外が打った管理コマンド</summary>
    public static void Command(PlayerControl player, string[] args)
    {
        if (!IsModerator(player)) { Reply(player, $"{args[0]} は、部屋主とモデレーターだけが使えます"); return; }
        if (lastUsed.TryGetValue(player.PlayerId, out var time) && Time.time >= time && Time.time - time < 3f) return;
        lastUsed[player.PlayerId] = Time.time;

        var by = NameOf(player);
        var rest = string.Join(" ", args.Skip(1)).RemoveHtmlTags().Replace("<", "").Replace(">", "").Trim();
        switch (args[0])
        {
            case "/mod":
                Reply(player, "モデレーターができること\n/kick ID 追い出す\n/ban ID BAN する\n/warn ID 理由 注意する\n/say 文 全員に伝言\n/end 廃村(試合中)\nID は /id で確認できます");
                break;
            case "/say":
                if (rest.Length == 0) Reply(player, "使い方: /say 文");
                else Announce($"{by}: {(rest.Length > 200 ? rest[..200] : rest)}");
                break;
            case "/end":
                if (!GameStates.IsInGame) { Reply(player, "/end は試合中に使えます"); break; }
                Announce($"モデレーターの {by} が廃村にしました");
                CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Draw);
                GameManager.Instance.LogicFlow.CheckEndCriteria();
                break;
            case "/kick":
            case "/ban":
            case "/warn":
                var error = $"使い方: {args[0]} ID(/id で確認できます)";
                var target = args.Length > 1 ? Guesser.FindTarget(args[1], out error) : null;
                if (target == null) { Reply(player, error); break; }
                // 部屋主とほかのモデレーターには使えない
                if (target == PlayerControl.LocalPlayer || target == player || IsModerator(target)) { Reply(player, "部屋主・モデレーター・自分は指定できません"); break; }
                var name = NameOf(target);
                if (args[0] == "/warn")
                {
                    var reason = string.Join(" ", args.Skip(2)).RemoveHtmlTags().Replace("<", "").Replace(">", "").Trim();
                    Announce($"{name} さんへ注意: {(reason.Length == 0 ? "ルールを守ってください" : reason)}");
                    break;
                }
                var client = target.GetClient();
                if (client == null) { Reply(player, "その人は追い出せません"); break; }
                var ban = args[0] == "/ban";
                if (ban) BanManager.AddBanPlayer(client);
                Logger.Info($"モデレーター {by} が {name} を {args[0]}", "Moderators");
                AmongUsClient.Instance.KickPlayer(client.Id, ban);
                Announce($"モデレーターの {by} が、{name} を{(ban ? "BAN しました" : "追い出しました")}");
                break;
        }
    }
}
