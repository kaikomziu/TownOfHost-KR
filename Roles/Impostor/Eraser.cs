using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] 記憶消し。キルボタン 1 回で相手に印を付けると、次の会議の後にその人の役職が消える。2 回でキル。 TheOtherRoles(-GM) の仕様を参考に作り直した。</summary>
public sealed class Eraser : RoleBase, IImpostor, IDoubleTrigger
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Eraser),
            player => new Eraser(player),
            CustomRoles.Eraser,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            67900,
            SetupOptionItem,
            "ers"
        );
    public Eraser(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Uses;
    private enum OptionName { EraserUses }
    private static void SetupOptionItem()
    {
        Uses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.EraserUses, new(1, 10, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private readonly HashSet<byte> marks = new();

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();
    public override void Add() => Player.AddDoubleTrigger();
    /// <summary>消せる役職か(キルボタンがクルー側の画面にだけ出る役職は消さない)</summary>
    private static bool CanErase(PlayerControl target)
    {
        var role = target.GetCustomRole();
        if (role is CustomRoles.Crewmate || role.IsImpostorTeam()) return false;
        return role.GetRoleInfo() is not { IsDesyncImpostor: true };
    }
    public bool NeedsDoubleTrigger(PlayerControl target) => remaining > 0 && !marks.Contains(target.PlayerId) && CanErase(target);
    public bool SingleAction(PlayerControl killer, PlayerControl target)
    {
        if (!NeedsDoubleTrigger(target)) return false;
        marks.Add(target.PlayerId);
        remaining--;
        SendRPC();
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public bool DoubleAction(PlayerControl killer, PlayerControl target) => true;
    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost || marks.Count == 0) return;
        foreach (var id in marks)
        {
            var target = Utils.GetPlayerById(id);
            if (target == null || !target.IsAlive() || !CanErase(target)) continue;
            target.RpcSetCustomRole(CustomRoles.Crewmate);
            target.MarkDirtySettings();
        }
        marks.Clear();
        GameData.Instance.RecomputeTaskCounts();
        Utils.NotifyRoles();
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && marks.Contains(seen.PlayerId) ? Utils.ColorString(Palette.ImpostorRed, "✖") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
