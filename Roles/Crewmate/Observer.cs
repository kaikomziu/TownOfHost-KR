using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 観察者。会議で投票した相手を監視する。監視している人が死ぬと、全員の画面が光る。
/// TownOfHost-Fun の仕様を参考に作り直した。
/// </summary>
public sealed class Observer : RoleBase, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Observer),
            player => new Observer(player),
            CustomRoles.Observer,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            45400,
            SetupOptionItem,
            "obs",
            "#7ed6a5"
        );
    public Observer(PlayerControl player) : base(RoleInfo, player)
    { remaining = MaxUses.GetInt(); }

    private static OptionItem MaxUses;
    private enum OptionName { ObserverUses }
    private static void SetupOptionItem()
    {
        MaxUses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.ObserverUses, new(1, 15, 1), 10, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private byte voted = byte.MaxValue;
    private readonly HashSet<byte> watching = new();

    public override void OnStartMeeting() => voted = byte.MaxValue;
    public override (byte? votedForId, int? numVotes, bool doVote) ModifyVote(byte voterId, byte sourceVotedForId, bool isIntentional)
    {
        if (voterId == Player.PlayerId && isIntentional) voted = sourceVotedForId;
        return base.ModifyVote(voterId, sourceVotedForId, isIntentional);
    }
    public override void AfterMeetingTasks()
    {
        var id = voted;
        voted = byte.MaxValue;
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive() || remaining <= 0 || id == Player.PlayerId) return;
        var target = Utils.GetPlayerById(id);
        if (target == null || !target.IsAlive() || !watching.Add(id)) return;
        remaining--;
        SendRPC();
    }
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
        sender.Writer.Write(string.Join(",", watching));
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        remaining = reader.ReadInt32();
        watching.Clear();
        foreach (var s in reader.ReadString().Split(','))
            if (byte.TryParse(s, out var id)) watching.Add(id);
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || watching.Count == 0 || !player.IsAlive()) return;
        foreach (var id in watching.ToArray())
        {
            var target = Utils.GetPlayerById(id);
            if (target != null && target.IsAlive()) continue;
            watching.Remove(id);
            SendRPC();
            var reason = PlayerState.GetByPlayerId(id).DeathReason;
            if (reason is CustomDeathReason.Vote or CustomDeathReason.Disconnected) continue;
            foreach (var p in Main.AllAlivePlayerControls) p.KillFlash();
        }
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && watching.Contains(seen.PlayerId) ? Utils.ColorString(RoleInfo.RoleColor, "◇") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
