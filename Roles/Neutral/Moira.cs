using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] モイラ。会議で自分に投票してから 2 人に投票すると、会議のあとにその 2 人の役職が入れ替わる。
/// 回数を使い切って生き残ると勝利を横取りする。SuperNewRoles の Moira から。
/// ホストだけで動かすため、キルボタンや能力ボタンを持つ役職は入れ替わらない(本人には成否を知らせない)。
/// </summary>
public sealed class Moira : RoleBase, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Moira),
            player => new Moira(player),
            CustomRoles.Moira,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            52500,
            SetupOptionItem,
            "moi",
            "#c58bd6"
        );
    public Moira(PlayerControl player) : base(RoleInfo, player, () => HasTask.False) => remaining = MaxUses.GetInt();

    private static OptionItem MaxUses;
    private enum OptionName { MoiraUses }
    private static void SetupOptionItem()
    {
        MaxUses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.MoiraUses, new(1, 10, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private bool selecting;
    private bool locked;
    private byte first = byte.MaxValue;
    private byte second = byte.MaxValue;

    public override void OnStartMeeting()
    {
        selecting = locked = false;
        first = second = byte.MaxValue;
    }
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    private void Tell(string key, params object[] args)
        => RoleTools.Tell(Player, RoleTools.Title(RoleInfo), string.Format(GetString(key), args));

    // true を返した投票は取り消され、もう一度投票できる
    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive() || locked || remaining <= 0) return false;
        if (!selecting)
        {
            if (votedFor == null || votedFor.PlayerId != Player.PlayerId) return false;
            selecting = true;
            first = byte.MaxValue;
            Tell("MoiraStart", remaining);
            return true;
        }
        if (votedFor == null)
        {
            selecting = false;
            Tell("MoiraCancel");
            return true;
        }
        var id = votedFor.PlayerId;
        if (id == Player.PlayerId || !votedFor.IsAlive() || votedFor.Is(CustomRoles.GM)) { Tell("MoiraInvalidTarget"); return true; }
        if (first == byte.MaxValue)
        {
            first = id;
            Tell("MoiraFirst", RoleTools.Name(id));
            return true;
        }
        if (first == id)
        {
            first = byte.MaxValue;
            Tell("MoiraRemoved", RoleTools.Name(id));
            return true;
        }
        second = id;
        selecting = false;
        locked = true;
        remaining--;
        SendRPC();
        Tell("MoiraReady", RoleTools.Name(first), RoleTools.Name(second));
        return true;
    }

    private static bool CanSwap(CustomRoles role)
    {
        var info = role.GetRoleInfo();
        var team = role.GetCustomRoleTypes();
        if (team is CustomRoleTypes.Impostor or CustomRoleTypes.Madmate) return false;
        return info == null || (!info.IsDesyncImpostor && info.BaseRoleType() == RoleTypes.Crewmate);
    }

    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost || !locked) return;
        locked = false;
        var a = Utils.GetPlayerById(first);
        var b = Utils.GetPlayerById(second);
        if (a == null || b == null || !a.IsAlive() || !b.IsAlive()) return;
        var roleA = a.GetCustomRole();
        var roleB = b.GetCustomRole();
        if (roleA == roleB || !CanSwap(roleA) || !CanSwap(roleB)) return;
        Logger.Info($"役職を入れ替え: {a.GetNameWithRole()} / {b.GetNameWithRole()}", "Moira");
        a.RpcSetCustomRole(roleB);
        b.RpcSetCustomRole(roleA);
        GameData.Instance.RecomputeTaskCounts();
        Utils.SyncAllSettings();
        _ = new LateTask(() =>
        {
            foreach (var p in new[] { a, b })
                RoleTools.Tell(p, RoleTools.Title(RoleInfo), string.Format(GetString("MoiraSwapped"), Utils.GetRoleName(p.GetCustomRole())));
            Utils.NotifyRoles(NoCache: true);
        }, 3f, "Moira");
    }
    /// <summary>勝利を横取りできる状態か</summary>
    public bool CanSteal() => Player.IsAlive() && remaining <= 0;

    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : RoleInfo.RoleColor, $"({remaining})");
}
