using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] 賭博師。自分が投票した人が追放されると当たり。決めた回数当てると単独勝利</summary>
public sealed class Gambler : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Gambler),
            player => new Gambler(player),
            CustomRoles.Gambler,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            51200,
            SetupOptionItem,
            "gb",
            "#d4af37"
        );
    public Gambler(PlayerControl player)
    : base(RoleInfo, player, () => HasTask.False) { }

    private static OptionItem OptionHits;
    enum OptionName { GamblerHits }
    private static void SetupOptionItem()
    {
        OptionHits = IntegerOptionItem.Create(RoleInfo, 10, OptionName.GamblerHits, new(1, 10, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }
    private int hits;
    private byte guess = byte.MaxValue;

    public override void OnStartMeeting() => guess = byte.MaxValue;
    public override (byte? votedForId, int? numVotes, bool doVote) ModifyVote(byte voterId, byte sourceVotedForId, bool isIntentional)
    {
        if (voterId == Player.PlayerId && isIntentional) guess = sourceVotedForId;
        return base.ModifyVote(voterId, sourceVotedForId, isIntentional);
    }
    public override void OnExileWrapUp(NetworkedPlayerInfo exiled, ref bool DecidedWinner)
    {
        var picked = guess;
        guess = byte.MaxValue;
        if (!AmongUsClient.Instance.AmHost || DecidedWinner || !Player.IsAlive()) return;
        if (picked != exiled.PlayerId || exiled.PlayerId == Player.PlayerId) return;
        // ジェスターが追放された時は、ジェスターの勝ちを優先する
        if (PlayerState.GetByPlayerId(exiled.PlayerId).MainRole == CustomRoles.Jester) return;
        hits++;
        SendRPC();
        if (hits < OptionHits.GetInt()) return;
        CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Gambler);
        CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
        DecidedWinner = true;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(RoleInfo.RoleColor, $"({hits}/{OptionHits.GetInt()})");

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(hits);
    }
    public override void ReceiveRPC(MessageReader reader) => hits = reader.ReadInt32();
}
