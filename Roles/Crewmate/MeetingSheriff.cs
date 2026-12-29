using AmongUs.GameOptions;

using TownOfHost.Modules;
using TownOfHost.Roles.Core;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 会議シェリフ。会議中に「/sh 色かID」で撃つ。撃てない相手なら自分が死ぬ。
/// 役職の案は SuperNewRoles の MeetingSheriff から(コードは新しく作ったもの)。
/// </summary>
public sealed class MeetingSheriff : RoleBase, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(MeetingSheriff),
            player => new MeetingSheriff(player),
            CustomRoles.MeetingSheriff,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            41700,
            SetupOptionItem,
            "ms",
            "#f8cd46"
        );
    public MeetingSheriff(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        remainingShots = OptionShots.GetInt();
    }
    private static OptionItem OptionShots;
    private static OptionItem OptionMultiple;
    private static OptionItem OptionKillMadmate;
    private static OptionItem OptionKillNeutral;
    enum OptionName
    {
        MeetingSheriffShots,
        MeetingSheriffMultiplePerMeeting,
        NewSheriffKillMadmate,
        NewSheriffKillNeutral
    }
    private static void SetupOptionItem()
    {
        OptionShots = IntegerOptionItem.Create(RoleInfo, 10, OptionName.MeetingSheriffShots, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
        OptionMultiple = BooleanOptionItem.Create(RoleInfo, 11, OptionName.MeetingSheriffMultiplePerMeeting, true, false);
        OptionKillMadmate = BooleanOptionItem.Create(RoleInfo, 12, OptionName.NewSheriffKillMadmate, true, false);
        OptionKillNeutral = BooleanOptionItem.Create(RoleInfo, 13, OptionName.NewSheriffKillNeutral, true, false);
    }

    private const string Title = "<b><color=#f8cd46>【会議シェリフ】</color></b>";
    private int remainingShots;
    private bool shotThisMeeting;

    private bool selecting;

    public override void OnStartMeeting()
    {
        shotThisMeeting = false;
        selecting = false;
    }

    // 自分に投票してから相手に投票すると撃つ
    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive()) return false;
        if (!selecting)
        {
            if (votedFor == null || votedFor.PlayerId != Player.PlayerId) return false;
            if (remainingShots <= 0 || (shotThisMeeting && !OptionMultiple.GetBool())) return false;
            selecting = true;
            Reply("撃つ相手に投票してください(スキップで取りやめ)");
            return true;
        }
        selecting = false;
        if (votedFor == null || votedFor.PlayerId == Player.PlayerId)
        {
            Reply("取りやめました。ふつうに投票できます");
            return true;
        }
        var id = votedFor.PlayerId;
        // 投票の処理が終わってから撃つ(自分が死ぬことがあるため)
        _ = new LateTask(() => Shoot(new[] { "/sh", id.ToString() }), 0.2f, "SheriffByVote");
        return true;
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
        => Guesser.IdMark(Player, seer, seen ?? seer, isForMeeting);

    public void Shoot(string[] args)
    {
        if (!GameStates.IsMeeting || MeetingVoteManager.Instance == null) { Reply("会議中にだけ使えます"); return; }
        if (!Player.IsAlive()) { Reply("死んでいるので使えません"); return; }
        if (args.Length < 2) { Reply($"自分に投票すると、投票だけで撃てます。\n/sh 色かID(残り{remainingShots}回)\n例: /sh 赤"); return; }
        if (remainingShots <= 0) { Reply("もう撃てる回数がありません"); return; }
        if (shotThisMeeting && !OptionMultiple.GetBool()) { Reply("この会議ではもう使いました"); return; }

        var target = Guesser.FindTarget(args[1], out var error);
        if (target == null) { Reply(error); return; }
        if (target.PlayerId == Player.PlayerId) { Reply("自分は指定できません"); return; }
        if (!target.IsAlive() || target.Is(CustomRoles.GM)) { Reply("その人は指定できません"); return; }

        remainingShots--;
        shotThisMeeting = true;
        var success = SheriffTarget.CanKill(target, OptionKillMadmate.GetBool(), OptionKillNeutral.GetBool());
        Logger.Info($"{Player.GetNameWithRole()} が {target.GetNameWithRole()} を撃った => {(success ? "成功" : "誤射")}", "MeetingSheriff");
        Guesser.KillInMeeting(Player, success ? target : Player,
            success ? CustomDeathReason.Kill : CustomDeathReason.Misfire, "会議シェリフ", Title);
    }

    public static void OnCommand(PlayerControl player, string[] args)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        args = System.Array.FindAll(args, a => a != "");
        if (player.GetRoleClass() is MeetingSheriff sheriff) sheriff.Shoot(args);
        else if (player.AmOwner) HudManager.Instance.Chat.AddChat(player, "あなたは会議シェリフではありません");
        else Utils.SendMessage("あなたは会議シェリフではありません", player.PlayerId, Title);
    }

    private void Reply(string text)
    {
        // 部屋主宛てはネットに送っても自分に届かないので、画面に直接出す
        if (Player.AmOwner) HudManager.Instance.Chat.AddChat(Player, $"{Title}\n{text}");
        else Utils.SendMessage(text, Player.PlayerId, Title);
    }
}
