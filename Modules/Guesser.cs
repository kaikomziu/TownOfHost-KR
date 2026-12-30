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
    GuessMenu Menu { get; }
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

        if ((player.GetRoleClass() as IGuesser ?? Roles.AddOns.SnrAddons.GetGuesser(player)) is not IGuesser guesser) { Reply(player, "あなたはゲッサーではありません"); return; }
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

        Shoot(player, guesser, target, role);
    }

    /// <summary>推理を判定して、当たれば相手が、外れれば自分が死ぬ</summary>
    public static void Shoot(PlayerControl player, IGuesser guesser, PlayerControl target, CustomRoles role)
    {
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

    /// <summary>色の呼び方から色番号を探す(無ければ -1)</summary>
    public static int FindColor(string word)
    {
        word = word.Replace("色", "");
        return word == "" ? -1 : Array.FindIndex(ColorNames, names => names.Any(n => n.Replace("色", "").Equals(word, StringComparison.OrdinalIgnoreCase)));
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

    /// <summary>投票で選べる役職(今の設定で出るものと、素のクルー・インポスター)</summary>
    public static CustomRoles[] GuessableRoles()
        => Enum.GetValues<CustomRoles>()
            .Where(r => r < CustomRoles.NotAssigned && r != CustomRoles.GM
                && (r is CustomRoles.Crewmate or CustomRoles.Impostor || r.IsEnable()))
            .ToArray();

    private static string Usage(IGuesser guesser)
    {
        var sb = new StringBuilder($"自分に投票すると、投票だけで当てられます(ほかの人に見えません)。\n/bt 色かID 役職名(残り{guesser.RemainingShots}回)\n例: /bt 赤 シェリフ\n");
        foreach (var p in Main.AllAlivePlayerControls.OrderBy(p => p.PlayerId))
            sb.Append($"{p.PlayerId}: {p.Data.PlayerName}\n");
        return sb.ToString();
    }

    /// <summary>本人にだけ返事をする</summary>
    public static void Reply(PlayerControl player, string text)
    {
        // 部屋主宛てはネットに送っても自分に届かないので、画面に直接出す
        if (player.AmOwner) HudManager.Instance.Chat.AddChat(player, $"{Title}\n{text}");
        else Utils.SendMessage(text, player.PlayerId, Title);
    }
}

/// <summary>
/// [TOH-KR] ゲッサーの投票操作。自分に投票 → 相手 → 陣営 → 役職、の順に投票して当てる。
/// 陣営と役職は「生きている人」に割り当てて、本人にだけ一覧を出す。長くならないように 1 ページは 5 行まで。
/// </summary>
public sealed class GuessMenu
{
    private const int MaxRows = 5;

    private enum Step { None, Target, Team, Role }
    private Step step;
    private byte target;
    private int page;
    private CustomRoles[] roles;
    private CustomRoleTypes[] teams;
    private CustomRoleTypes team;
    private byte[] keys;

    public void Reset() => step = Step.None;

    public bool OnSelectVote(PlayerControl player, IGuesser guesser, PlayerControl votedFor)
    {
        if (!player.IsAlive()) return false;
        if (step == Step.None)
        {
            if (votedFor == null || votedFor.PlayerId != player.PlayerId || guesser.RemainingShots <= 0 || !guesser.CanShootAgain) return false;
            step = Step.Target;
            Guesser.Reply(player, "当てたい相手に投票してください(スキップで取りやめ)");
            return true;
        }
        if (step == Step.Target)
        {
            if (votedFor == null || votedFor.PlayerId == player.PlayerId) return Cancel(player);
            if (!votedFor.IsAlive() || votedFor.Is(CustomRoles.GM)) { Guesser.Reply(player, "その人は指定できません"); return true; }
            target = votedFor.PlayerId;
            roles = Guesser.GuessableRoles();
            teams = roles.Select(r => r.GetCustomRoleTypes()).Distinct().OrderBy(t => t).ToArray();
            page = 0;
            step = Step.Team;
            Show(player);
            return true;
        }
        var count = step == Step.Team ? teams.Length : RolesOfTeam().Length;
        // スキップは次のページ、最後のページでは取りやめ
        if (votedFor == null)
        {
            page++;
            if (page * keys.Length >= count) return Cancel(player);
            Show(player);
            return true;
        }
        var key = System.Array.IndexOf(keys, votedFor.PlayerId);
        var index = page * keys.Length + key;
        if (key < 0 || index >= count) { Guesser.Reply(player, "一覧にある人に投票してください"); return true; }
        if (step == Step.Team)
        {
            team = teams[index];
            page = 0;
            step = Step.Role;
            Show(player);
            return true;
        }
        var role = RolesOfTeam()[index];
        var targetId = target;
        step = Step.None;
        // 投票の処理が終わってから判定する(自分が死ぬことがあるため)
        _ = new LateTask(() =>
        {
            var victim = Utils.GetPlayerById(targetId);
            if (!GameStates.IsMeeting || MeetingVoteManager.Instance == null || !player.IsAlive()) return;
            if (victim == null || !victim.IsAlive()) { Guesser.Reply(player, "相手はもう死んでいます"); return; }
            Guesser.Shoot(player, guesser, victim, role);
        }, 0.2f, "GuessByVote");
        return true;
    }

    private CustomRoles[] RolesOfTeam() => roles.Where(r => r.GetCustomRoleTypes() == team).ToArray();

    private bool Cancel(PlayerControl player)
    {
        step = Step.None;
        Guesser.Reply(player, "取りやめました。ふつうに投票できます");
        return true;
    }

    private static string TeamName(CustomRoleTypes type) => type switch
    {
        CustomRoleTypes.Impostor => "インポスター陣営",
        CustomRoleTypes.Madmate => "マッドメイト",
        CustomRoleTypes.Neutral => "第三陣営",
        _ => "クルー陣営",
    };

    private void Show(PlayerControl player)
    {
        keys = Main.AllAlivePlayerControls.Select(p => p.PlayerId).OrderBy(id => id).Take(MaxRows).ToArray();
        var labels = step == Step.Team
            ? teams.Select(TeamName).ToArray()
            : RolesOfTeam().Select(r => GetString(r.ToString())).ToArray();
        var pages = (labels.Length + keys.Length - 1) / keys.Length;
        var what = step == Step.Team ? "陣営" : "役職";
        var sb = new StringBuilder($"{RoleTools.Name(target)} の{what}を投票で選ぶ({page + 1}/{pages})\n");
        for (var i = 0; i < keys.Length && page * keys.Length + i < labels.Length; i++)
            sb.Append($"{RoleTools.Name(keys[i])} → {labels[page * keys.Length + i]}\n");
        sb.Append(page + 1 < pages ? "スキップ → 次のページ" : "スキップ → 取りやめ");
        Guesser.Reply(player, sb.ToString());
    }
}
