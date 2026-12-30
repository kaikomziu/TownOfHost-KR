using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HarmonyLib;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;

namespace TownOfHost;

/// <summary>
/// [TOH-KR] 称号(実績)と戦績。かるわかの SuperHostRoles+(SuperNewRoles 改変)の SHRMoreTools から移植した。
/// 部屋主のパソコンの TOHKR_DATA/titles.txt に保存する。外には送らない。
/// </summary>
public static class Titles
{
    private const string Title = "<b><color=#ffd700>【称号】</color></b>";
    private static readonly string FilePath = Main.DataDirectory + "/titles.txt";

    private sealed class Record
    {
        public int Games, Wins, ImpWins, CrewSurviveWins, NeutralWins, Streak, BestStreak, Kills, Survived, Exiled, CrewWins, Losses, LoseStreak, BestLoseStreak, Tasks;
    }

    private static readonly (string Id, string Name, Func<Record, bool> Check)[] TitleDefs =
    {
        ("first", "初勝利", r => r.Wins >= 1),
        ("games10", "常連さん（10戦）", r => r.Games >= 10),
        ("games50", "ベテラン（50戦）", r => r.Games >= 50),
        ("imp3", "影の実力者（インポスター3勝）", r => r.ImpWins >= 3),
        ("imp10", "インポスターの鑑（インポスター10勝）", r => r.ImpWins >= 10),
        ("crew3", "生き残りの達人（クルー生存勝利3回）", r => r.CrewSurviveWins >= 3),
        ("neutral1", "わが道を行く（第三陣営で勝利）", r => r.NeutralWins >= 1),
        ("streak3", "波に乗る（3連勝）", r => r.BestStreak >= 3),
        ("streak5", "止まらない（5連勝）", r => r.BestStreak >= 5),
        // ---- 追加分 ----
        ("hello", "はじめまして（初参加）", r => r.Games >= 1),
        ("games100", "主（100戦）", r => r.Games >= 100),
        ("games300", "生ける伝説（300戦）", r => r.Games >= 300),
        ("wins10", "勝ち慣れ（10勝）", r => r.Wins >= 10),
        ("wins50", "常勝（50勝）", r => r.Wins >= 50),
        ("wins100", "百戦錬磨（100勝）", r => r.Wins >= 100),
        ("crew10", "船の守り手（クルー10勝）", r => r.CrewWins >= 10),
        ("crew30", "宇宙船の英雄（クルー30勝）", r => r.CrewWins >= 30),
        ("imp30", "恐怖の象徴（インポスター30勝）", r => r.ImpWins >= 30),
        ("neutral5", "第三の勢力（第三陣営5勝）", r => r.NeutralWins >= 5),
        ("neutral15", "混沌の支配者（第三陣営15勝）", r => r.NeutralWins >= 15),
        ("survive10", "しぶとい（生存10回）", r => r.Survived >= 10),
        ("survive50", "不死身（生存50回）", r => r.Survived >= 50),
        ("kill1", "初キル", r => r.Kills >= 1),
        ("kill10", "ハンター（10キル）", r => r.Kills >= 10),
        ("kill50", "処刑人（50キル）", r => r.Kills >= 50),
        ("kill100", "死神（100キル）", r => r.Kills >= 100),
        ("exiled10", "吊られ慣れ（追放10回）", r => r.Exiled >= 10),
        ("tasks100", "働き者（タスク100個）", r => r.Tasks >= 100),
        ("tasks500", "社畜（タスク500個）", r => r.Tasks >= 500),
        ("streak7", "無双（7連勝）", r => r.BestStreak >= 7),
        ("streak10", "神（10連勝）", r => r.BestStreak >= 10),
        ("lose5", "七転び八起き（5連敗）", r => r.BestLoseStreak >= 5),
        ("lose10", "不屈の魂（10連敗）", r => r.BestLoseStreak >= 10),
        ("losses50", "負けても楽しい（50敗）", r => r.Losses >= 50),
    };

    private static Dictionary<string, Record> records;
    private static readonly List<string> announcements = new();

    // フレンドコードで覚える。コードが無いとき(ローカルなど)は名前で覚える
    private static string KeyOf(PlayerControl player)
    {
        var code = player.Data.FriendCode;
        return string.IsNullOrEmpty(code) ? "name:" + NameOf(player) : code;
    }
    // 画面の名前は MOD の表示が付いたり変わったりするので、接続した時の名前を使う
    private static string NameOf(PlayerControl player) => player.GetClient()?.PlayerName ?? player.Data.PlayerName;

    private static void Load()
    {
        if (records != null) return;
        records = new();
        try
        {
            if (!File.Exists(FilePath)) return;
            foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
            {
                var c = line.Split('\t');
                if (c.Length < 16 || line.StartsWith("#")) continue;
                int Num(int i) => int.TryParse(c[i], out var value) ? value : 0;
                records[c[0]] = new Record
                {
                    Games = Num(1), Wins = Num(2), ImpWins = Num(3), CrewSurviveWins = Num(4), NeutralWins = Num(5),
                    Streak = Num(6), BestStreak = Num(7), Kills = Num(8), Survived = Num(9), Exiled = Num(10),
                    CrewWins = Num(11), Losses = Num(12), LoseStreak = Num(13), BestLoseStreak = Num(14), Tasks = Num(15),
                };
            }
        }
        catch (Exception ex) { Logger.Exception(ex, "Titles"); }
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(Main.DataDirectory);
            var lines = new List<string> { "# 称号と戦績(フレンドコード 試合 勝利 インポスター勝利 クルー生存勝利 第三陣営勝利 連勝 最高連勝 キル 生存 追放 クルー勝利 敗北 連敗 最高連敗 タスク)" };
            lines.AddRange(records.Select(kv =>
            {
                var r = kv.Value;
                return string.Join("\t", kv.Key, r.Games, r.Wins, r.ImpWins, r.CrewSurviveWins, r.NeutralWins, r.Streak, r.BestStreak,
                    r.Kills, r.Survived, r.Exiled, r.CrewWins, r.Losses, r.LoseStreak, r.BestLoseStreak, r.Tasks);
            }));
            File.WriteAllLines(FilePath, lines, new UTF8Encoding(false));
        }
        catch (Exception ex) { Logger.Exception(ex, "Titles"); }
    }

    /// <summary>試合終了時に、部屋主が 1 回だけ呼ぶ(役職の情報を消す前)</summary>
    public static void RecordResult()
    {
        var team = CustomWinnerHolder.WinnerTeam;
        if (Options.CurrentGameMode != CustomGameMode.Standard) return;
        if (team is CustomWinner.Draw or CustomWinner.None or CustomWinner.Default) return; // 廃村は数えない
        Load();
        var upload = new List<string>();
        foreach (var player in Main.AllPlayerControls)
        {
            var state = PlayerState.GetByPlayerId(player.PlayerId);
            if (state == null || player.Data.Disconnected || state.MainRole == CustomRoles.GM) continue;
            var key = KeyOf(player);
            if (!records.TryGetValue(key, out var r)) records[key] = r = new Record();
            var had = TitleDefs.Where(d => d.Check(r)).Select(d => d.Id).ToHashSet();

            r.Games++;
            r.Kills += state.GetKillCount(true);
            if (Utils.HasTasks(player.Data, false)) r.Tasks += Math.Max(0, state.GetTaskState().CompletedTasksCount);
            if (!state.IsDead) r.Survived++;
            else if (state.DeathReason == CustomDeathReason.Vote) r.Exiled++;

            var name = NameOf(player);
            if (Main.winnerList.Contains(player.PlayerId))
            {
                r.Wins++;
                r.LoseStreak = 0;
                r.Streak++;
                r.BestStreak = Math.Max(r.BestStreak, r.Streak);
                var type = state.MainRole.GetCustomRoleTypes();
                if (type == CustomRoleTypes.Neutral || team is not (CustomWinner.Impostor or CustomWinner.Crewmate)) r.NeutralWins++;
                else if (type is CustomRoleTypes.Impostor or CustomRoleTypes.Madmate) r.ImpWins++;
                else
                {
                    r.CrewWins++;
                    if (!state.IsDead) r.CrewSurviveWins++;
                }
                if (r.Streak >= 3) announcements.Add($"<color=#ffb000>{name} が {r.Streak} 連勝中！</color>");
            }
            else
            {
                r.Streak = 0;
                r.Losses++;
                r.LoseStreak++;
                r.BestLoseStreak = Math.Max(r.BestLoseStreak, r.LoseStreak);
            }
            foreach (var def in TitleDefs)
                if (!had.Contains(def.Id) && def.Check(r))
                    announcements.Add($"{name} が称号「<b>{def.Name}</b>」を獲得！");

            // フレンドコードのある人だけ、実績サイトへ送る
            if (!key.StartsWith("name:"))
                upload.Add(RecordsSite.Row(key, name,
                    ("games", r.Games), ("wins", r.Wins), ("imp_wins", r.ImpWins), ("crew_survive_wins", r.CrewSurviveWins),
                    ("neutral_wins", r.NeutralWins), ("streak", r.Streak), ("best_streak", r.BestStreak), ("kills", r.Kills),
                    ("survived", r.Survived), ("exiled", r.Exiled), ("crew_wins", r.CrewWins), ("losses", r.Losses),
                    ("lose_streak", r.LoseStreak), ("best_lose_streak", r.BestLoseStreak), ("tasks", r.Tasks)));
        }
        Save();
        RecordsSite.Upload(upload, NameOf(PlayerControl.LocalPlayer));
    }

    /// <summary>/title:自分(または ID・色で指定した人)の称号と通算の成績</summary>
    public static void Command(PlayerControl source, string[] args)
    {
        var target = source;
        if (args.Length > 1)
        {
            target = Guesser.FindTarget(args[1], out var error);
            if (target == null) { Utils.SendMessage(error, source.PlayerId, Title); return; }
        }
        Load();
        var name = NameOf(target);
        if (!records.TryGetValue(KeyOf(target), out var r))
        {
            Utils.SendMessage($"{name} の記録はまだありません", source.PlayerId, Title);
            return;
        }
        var got = TitleDefs.Where(d => d.Check(r)).Select(d => d.Name).ToArray();
        Utils.SendMessage($"<b>{name} の称号({got.Length}/{TitleDefs.Length})</b>\n{(got.Length == 0 ? "まだありません" : string.Join("\n", got))}\n"
            + $"<size=75%>通算 {r.Wins} 勝 / {r.Games} 戦・今 {r.Streak} 連勝・最高 {r.BestStreak} 連勝・{r.Kills} キル・タスク {r.Tasks} 個" + (RecordsSite.Enabled ? $"\nサイト: {RecordsSite.Address}" : "") + "</size>",
            source.PlayerId, Title, removeTags: false);
    }

    // ロビーに戻ったら、獲得した称号と連勝を知らせる
    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Start))]
    private static class LobbyPatch
    {
        public static void Postfix()
        {
            if (!AmongUsClient.Instance.AmHost || announcements.Count == 0) return;
            _ = new LateTask(() =>
            {
                if (announcements.Count == 0 || !GameStates.IsLobby) return;
                Utils.SendMessage(string.Join("\n", announcements), byte.MaxValue, Title, removeTags: false);
                announcements.Clear();
            }, 9f, "TitlesAnnounce");
        }
    }
}
