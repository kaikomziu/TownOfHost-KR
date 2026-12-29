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
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] さつまいも。会議のたびにクルーとマッドメイトが入れ替わり、勝つ陣営も変わる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class SatsumaAndImo : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SatsumaAndImo),
            player => new SatsumaAndImo(player),
            CustomRoles.SatsumaAndImo,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            69100,
            null,
            "sti",
            "#9900ff"
        );
    public SatsumaAndImo(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    public bool IsMad { get; private set; }
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(IsMad);
    }
    public override void ReceiveRPC(MessageReader reader) => IsMad = reader.ReadBoolean();
    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        IsMad = !IsMad;
        SendRPC();
    }
    public override string GetProgressText(bool comms = false)
        => IsMad ? Utils.ColorString(Palette.ImpostorRed, "(M)") : Utils.ColorString(Palette.CrewmateBlue, "(C)");
}
