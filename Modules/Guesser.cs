using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TownOfHost.Roles.Core;
using static TownOfHost.Translator;

namespace TownOfHost.Modules;

/// <summary>[TOH-KR] /bt で役職を当てられる役職</summary>
public interface IGuesser
{
    int RemainingShots { get; set; }
    bool ShotThisMeeting { get; set; }
    bool CanShootAgain { get; }
}

/// <summary>[TOH-KR] ゲッサーの「/bt 色かID 役職」の処理(部屋主だけが判定する)</summary>
public static class Guesser
{
    private const string Title = "<b><color=#f5e663>【ゲッサー】</color></b>";

    // 色の呼び方(番号はゲームの色番号)
    private static readonly string[][] ColorNames =
    {
        new[] { "赤", "あか", "red" },
        new[] { "青", "あお", "blue" },
        new[] { "緑", "みどり", "green" },
        new[] { "ピンク", "桃", "pink" },
        new[] { "オレンジ", "橙", "orange" },
        new[] { "黄", "黄色", "きいろ", "yellow" },
        new[] { "黒", "くろ", "black" },
        new[] { "白", "しろ", "white" },
        new[] { "紫", "むらさき", "purple" },
        new[] { "茶", "茶色", "brown" },
        new[] { "水", "水色", "シアン", "cyan" },
        new[] { "黄緑", "ライム", "lime" },
        new[] { "栗", "マルーン", "えんじ", "maroon" },
        new[] { "薔薇", "バラ", "ローズ", "rose" },
        new[] { "バナナ", "banana" },
        new[] { "灰", "灰色", "グレー", "gray" },
        new[] { "タン", "ベージュ", "tan" },
        new[] { "珊瑚", "サンゴ", "コーラル", "coral" },
    };

    /// <summary>会議中、ゲッサー本人にだけ、生きている人の名前の横に ID を出す</summary>
    public static string IdMark(PlayerControl guesser, PlayerControl seer, PlayerControl seen, bool isForMeeting)
    {
        if (!isForMeeting || seer.PlayerId != guesser.PlayerId || !guesser.IsAlive() || !seen.IsAlive()) return "";
        return Utils.ColorString(UnityEngine.Color.yellow, $" [{seen.PlayerId}]");
    }

    public static void OnCommand(PlayerControl player, string[] args)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        args = args.Where(a => a != "").ToArray();

        if (player.GetRoleClass() is not IGuesser guesser) { Reply(player, "あなたはゲッサーではありません"); return; }
        if (!GameStates.IsInGame || !GameStates.IsMeeting || MeetingVoteManager.Instance == null) { Reply(player, "会議中にだけ使えます"); return; }
        if (!player.IsAlive()) { Reply(player, "死んでいるので使えません"); return; }
        if (args.Length < 3) { Reply(player, Usage(guesser)); return; }
        if (guesser.RemainingShots <= 0) { Reply(player, "もう当てられる回数がありません"); return; }
        if (!guesser.CanShootAgain) { Reply(player, "この会議ではもう使いました"); return; }

        var target = FindTarget(args[1], out var error);
        if (target == null) { Reply(player, error); return; }
        if (target.PlayerId == player.PlayerId) { Reply(player, "自分は指定できません"); return; }
        if (!target.IsAlive() || target.Is(CustomRoles.GM)) { Reply(player, "その人は指定できません"); return; }

        if (!TryFindRole(string.Join("", args.Skip(2)), out var role)) { Reply(player, "役職名が分かりません。/n r の役職名で書いてください"); return; }

        guesser.RemainingShots--;
        guesser.ShotThisMeeting = true;
        var correct = target.GetCustomRole() == role;
        var dead = correct ? target : player;
        Logger.Info($"{player.GetNameWithRole()} が {target.GetNameWithRole()} を {role} と推理 => {(correct ? "的中" : "外れ")}", "Guesser");
        KillInMeeting(player, dead, CustomDeathReason.Guess, "ゲッサー", Title);
    }

    /// <summary>会議中に、能力で 1 人を死なせる(会議シェリフと共通)</summary>
    public static void KillInMeeting(PlayerControl killer, PlayerControl dead, CustomDeathReason reason, string ability, string title)
    {
        var id = dead.PlayerId;
        var name = dead.Data.PlayerName;
        var state = PlayerState.GetByPlayerId(id);
        state.DeathReason = reason;
        dead.SetRealKiller(killer);
        dead.RpcExileV2();
        state.SetDead();
        MeetingVoteManager.Instance?.OnDiedInMeeting(id);
        Roles.Crewmate.Balance.OnDiedInMeeting(id);
        MeetingHudPatch.CheckForDeathOnExile(reason, id);
        Utils.SendMessage($"{name} は{ability}の能力で死亡しました", byte.MaxValue, title);
        _ = new LateTask(() => MeetingVoteManager.Instance?.CheckAndEndMeeting(), 1f, "MeetingKillCheckEnd");
    }

    public static PlayerControl FindTarget(string word, out string error)
    {
        error = "その人が見つかりません。色の名前か ID で指定してください";
        if (byte.TryParse(word, out var id)) return Utils.GetPlayerById(id);

        word = word.Replace("色", "");
        var color = Array.FindIndex(ColorNames, names => names.Any(n => n.Replace("色", "").Equals(word, StringComparison.OrdinalIgnoreCase)));
        if (color < 0) return null;
        var found = Main.AllAlivePlayerControls.Where(p => p.Data.DefaultOutfit.ColorId == color).ToList();
        if (found.Count > 1) error = "同じ色の人が複数います。ID で指定してください";
        return found.Count == 1 ? found[0] : null;
    }

    private static bool TryFindRole(string word, out CustomRoles role)
    {
        static string Normalize(string s) => s.RemoveHtmlTags().Replace(" ", "").Replace("　", "").ToLowerInvariant();
        word = Normalize(word);
        if (word == "クルー") word = Normalize(GetString(nameof(CustomRoles.Crewmate)));
        if (word == "インポ") word = Normalize(GetString(nameof(CustomRoles.Impostor)));

        foreach (var candidate in Enum.GetValues<CustomRoles>())
        {
            if (candidate >= CustomRoles.NotAssigned || candidate == CustomRoles.GM) continue;
            if (word == Normalize(GetString(candidate.ToString())) || word == Normalize(candidate.ToString()))
            {
                role = candidate;
                return true;
            }
        }
        role = default;
        return false;
    }

    private static string Usage(IGuesser guesser)
    {
        var sb = new StringBuilder($"/bt 色かID 役職名(残り{guesser.RemainingShots}回)\n例: /bt 赤 シェリフ\n");
        foreach (var p in Main.AllAlivePlayerControls.OrderBy(p => p.PlayerId))
            sb.Append($"{p.PlayerId}: {p.Data.PlayerName}\n");
        return sb.ToString();
    }

    /// <summary>本人にだけ返事をする</summary>
    private static void Reply(PlayerControl player, string text)
    {
        // 部屋主宛てはネットに送っても自分に届かないので、画面に直接出す
        if (player.AmOwner) HudManager.Instance.Chat.AddChat(player, $"{Title}\n{text}");
        else Utils.SendMessage(text, player.PlayerId, Title);
    }
}
