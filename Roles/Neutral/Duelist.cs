using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] 決闘者。会議で自分に投票してから相手に投票すると、宿敵になる。2 人のうち生き残った方は、
/// 相手が死んでいれば追加勝利。期限までに決めないと自殺する。TownOfHost_L(元は TOH-Y)の仕様を参考に作り直した。
/// </summary>
public sealed class Duelist : RoleBase, IVoteSelector, IAdditionalWinner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Duelist),
            player => new Duelist(player),
            CustomRoles.Duelist,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            52900,
            SetupOptionItem,
            "due",
            "#d9534f"
        );
    public Duelist(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem MeetingLimit;
    private enum OptionName { DuelistMeetingLimit }
    private static void SetupOptionItem()
    {
        MeetingLimit = IntegerOptionItem.Create(RoleInfo, 10, OptionName.DuelistMeetingLimit, new(1, 10, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private byte nemesisId = byte.MaxValue;
    private int meetings;
    private bool selecting;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(nemesisId);
    }
    public override void ReceiveRPC(MessageReader reader) => nemesisId = reader.ReadByte();

    public override void OnStartMeeting()
    {
        selecting = false;
        if (!Player.IsAlive() || nemesisId != byte.MaxValue) return;
        meetings++;
        MeetingMessages.Enqueue(Player.PlayerId,
            string.Format(GetString("DuelistRemind"), Mathf.Max(0, MeetingLimit.GetInt() - meetings) + 1), RoleTools.Title(RoleInfo));
    }
    private void Tell(string key, params object[] args)
        => RoleTools.Tell(Player, RoleTools.Title(RoleInfo), string.Format(GetString(key), args));

    // true を返した投票は取り消され、もう一度投票できる
    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive() || nemesisId != byte.MaxValue) return false;
        if (!selecting)
        {
            if (votedFor == null || votedFor.PlayerId != Player.PlayerId) return false;
            selecting = true;
            Tell("DuelistStart");
            return true;
        }
        if (votedFor == null)
        {
            selecting = false;
            Tell("DuelistCancel");
            return true;
        }
        if (votedFor.PlayerId == Player.PlayerId || !votedFor.IsAlive() || votedFor.Is(CustomRoles.GM))
        {
            Tell("DuelistInvalidTarget");
            return true;
        }
        selecting = false;
        nemesisId = votedFor.PlayerId;
        SendRPC();
        Tell("DuelistDecided", RoleTools.Name(nemesisId));
        RoleTools.Tell(votedFor, RoleTools.Title(RoleInfo), string.Format(GetString("DuelistChallenged"), RoleTools.Name(Player.PlayerId)));
        return true;
    }
    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return;
        if (nemesisId != byte.MaxValue || meetings < MeetingLimit.GetInt()) return;
        Logger.Info($"{Player.GetNameWithRole()} は宿敵を決めなかった", "Duelist");
        PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Suicide;
        Player.RpcMurderPlayer(Player);
    }
    public bool CheckWin(ref CustomRoles winnerRole)
    {
        var nemesis = Utils.GetPlayerById(nemesisId);
        if (nemesisId == byte.MaxValue) return false;
        var nemesisAlive = nemesis != null && nemesis.IsAlive();
        // 宿敵が勝ち残った時も、追加勝利にする
        if (nemesisAlive && !Player.IsAlive())
        {
            CustomWinnerHolder.WinnerIds.Add(nemesisId);
            CustomWinnerHolder.AdditionalWinnerRoles.Add(CustomRoles.Duelist);
        }
        return Player.IsAlive() && !nemesisAlive;
    }
    private string Mark(PlayerControl seer, PlayerControl seen, bool isForMeeting)
    {
        seen ??= seer;
        var pair = (Is(seer) && seen.PlayerId == nemesisId) || (seer.PlayerId == nemesisId && Is(seen));
        return pair ? Utils.ColorString(RoleInfo.RoleColor, "χ") : "";
    }
    public override void Add() => CustomRoleManager.MarkOthers.Add(Mark);
    public override void OnDestroy() => CustomRoleManager.MarkOthers.Remove(Mark);
}
