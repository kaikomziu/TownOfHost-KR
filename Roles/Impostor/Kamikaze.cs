using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] 神風。キルボタンを 1 回押すと相手に印を付け、2 回続けて押すと普通にキルする。
/// 自分が死ぬと、印の付いた人が道連れになる。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Kamikaze : RoleBase, IImpostor, IDoubleTrigger
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Kamikaze),
            player => new Kamikaze(player),
            CustomRoles.Kamikaze,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            46500,
            SetupOptionItem,
            "kmk"
        );
    public Kamikaze(PlayerControl player) : base(RoleInfo, player)
    { remaining = MaxMarks.GetInt(); }

    private static OptionItem MaxMarks;
    private enum OptionName { KamikazeMarks }
    private static void SetupOptionItem()
    {
        MaxMarks = IntegerOptionItem.Create(RoleInfo, 10, OptionName.KamikazeMarks, new(1, 10, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private readonly HashSet<byte> marks = new();

    public override void Add() => Player.AddDoubleTrigger();
    public bool SingleAction(PlayerControl killer, PlayerControl target)
    {
        if (remaining <= 0 || !marks.Add(target.PlayerId)) return false;
        remaining--;
        SendRPC();
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public bool DoubleAction(PlayerControl killer, PlayerControl target) => true;
    public bool NeedsDoubleTrigger(PlayerControl target) => remaining > 0 && !marks.Contains(target.PlayerId);

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
        sender.Writer.Write(string.Join(",", marks));
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        remaining = reader.ReadInt32();
        marks.Clear();
        foreach (var s in reader.ReadString().Split(','))
            if (byte.TryParse(s, out var id)) marks.Add(id);
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || marks.Count == 0 || player.IsAlive()) return;
        var targets = marks.Select(Utils.GetPlayerById).Where(p => p != null && p.IsAlive()).ToArray();
        marks.Clear();
        SendRPC();
        foreach (var target in targets)
        {
            PlayerState.GetByPlayerId(target.PlayerId).DeathReason = CustomDeathReason.FollowingSuicide;
            target.SetRealKiller(Player);
            target.RpcMurderPlayer(target);
        }
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && marks.Contains(seen.PlayerId) ? Utils.ColorString(Palette.ImpostorRed, "✦") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
}
