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

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] ポータル職人。ベントを 2 回使って出入口を置くと、次の会議の後から誰でも行き来できる。 TheOtherRoles(-GM) の仕様を参考に作り直した。</summary>
public sealed class Portalmaker : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Portalmaker),
            player => new Portalmaker(player),
            CustomRoles.Portalmaker,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            67400,
            SetupOptionItem,
            "ptl",
            "#4556a8"
        );
    public Portalmaker(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private Vector2? first, second;
    private bool open;
    private readonly Dictionary<byte, float> wait = new();

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!AmongUsClient.Instance.AmHost || second != null || !Player.IsAlive()) return false;
        if (first == null) first = Player.transform.position;
        else second = Player.transform.position;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write((first == null ? 0 : 1) + (second == null ? 0 : 1));
    }
    private int placed;
    public override void ReceiveRPC(MessageReader reader) => placed = reader.ReadInt32();
    public override void AfterMeetingTasks() => open = second != null;
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !open) return;
        foreach (var pc in Main.AllAlivePlayerControls)
        {
            if (!RoleTools.CanMove(pc) || Roles.Neutral.Pelican.IsSwallowed(pc.PlayerId)) continue;
            if (wait.TryGetValue(pc.PlayerId, out var until) && Time.time < until) continue;
            var pos = pc.GetTruePosition();
            Vector2 to;
            if (Vector2.Distance(pos, first.Value) < 0.4f) to = second.Value;
            else if (Vector2.Distance(pos, second.Value) < 0.4f) to = first.Value;
            else continue;
            wait[pc.PlayerId] = Time.time + 5f;
            pc.RpcSnapToForced(to);
        }
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(RoleInfo.RoleColor, $"({(first == null ? 0 : 1) + (second == null ? 0 : 1)}/2)");
}
