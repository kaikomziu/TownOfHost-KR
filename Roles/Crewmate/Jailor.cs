using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 看守。会議中に自分に投票してから相手を選ぶと、次の会議でその人を牢屋に入れる(投票が数えられない)。牢屋の相手をもう一度選ぶと処刑する。クルーを処刑すると能力を失う。
/// </summary>
public sealed class Jailor : RoleBase, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Jailor),
            player => new Jailor(player),
            CustomRoles.Jailor,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            73200,
            SetupOptionItem,
            "jlr",
            "#8a8f99"
        );
    public Jailor(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Uses;
    private enum OptionName { JailorUses }
    private static void SetupOptionItem()
    {
        Uses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.JailorUses, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private bool lost;
    /// <summary>次の会議で牢屋に入れる相手</summary>
    private byte next = byte.MaxValue;
    /// <summary>この会議で牢屋にいる相手</summary>
    private byte jailed = byte.MaxValue;

    private bool selecting;

    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive()) return false;
        if (!selecting)
        {
            if (votedFor == null || votedFor.PlayerId != Player.PlayerId || !(!lost && (remaining > 0 || jailed != byte.MaxValue))) return false;
            selecting = true;
            Reply(GetString("JailorStart"));
            return true;
        }
        selecting = false;
        if (votedFor == null || votedFor.PlayerId == Player.PlayerId || !votedFor.IsAlive() || votedFor.Is(CustomRoles.GM))
        {
            Reply(GetString("VotePickCancel"));
            return true;
        }
        if (votedFor.PlayerId == jailed) Execute(votedFor);
        else if (remaining <= 0) Reply(GetString("JailorNoUses"));
        else
        {
            if (next == byte.MaxValue) remaining--; // 同じ会議で選び直しても減らない
            next = votedFor.PlayerId;
            SendRPC();
            Reply(string.Format(GetString("JailorNext"), votedFor.Data.PlayerName));
        }
        return true;
    }
    private void Reply(string text) => RoleTools.Tell(Player, RoleTools.Title(RoleInfo), text);

    private void Execute(PlayerControl target)
    {
        jailed = byte.MaxValue;
        var crew = target.Is(CustomRoleTypes.Crewmate);
        if (crew) lost = true;
        SendRPC();
        if (crew) Reply(GetString("JailorLost"));
        Guesser.KillInMeeting(Player, target, CustomDeathReason.Execution, GetString("Jailor"), RoleTools.Title(RoleInfo));
    }
    public override void OnStartMeeting()
    {
        selecting = false;
        var target = next == byte.MaxValue ? null : Utils.GetPlayerById(next);
        next = byte.MaxValue;
        jailed = !lost && Player.IsAlive() && target != null && target.IsAlive() ? target.PlayerId : byte.MaxValue;
        SendRPC();
    }
    public override string MeetingAddMessage()
        => jailed == byte.MaxValue || !Player.IsAlive() ? "" : string.Format(GetString("JailorAnnounce"), Utils.GetPlayerById(jailed)?.Data?.PlayerName);
    public override (byte? votedForId, int? numVotes, bool doVote) ModifyVote(byte voterId, byte sourceVotedForId, bool isIntentional)
        => voterId == jailed && Player.IsAlive() ? (MeetingVoteManager.Skip, 0, true) : (null, null, true);
    public override void AfterMeetingTasks() => jailed = byte.MaxValue;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
        sender.Writer.Write(jailed);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        remaining = reader.ReadInt32();
        jailed = reader.ReadByte();
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && isForMeeting && seen.PlayerId == jailed ? Utils.ColorString(RoleInfo.RoleColor, "▦") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(!lost && remaining > 0 ? Color.yellow : Color.gray, $"({(lost ? 0 : remaining)})");
}
