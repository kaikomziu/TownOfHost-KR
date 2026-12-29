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

/// <summary>[TOH-KR] ベスト冤罪ヤー。能力は無く、最初の会議が終わると死ぬ。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class BestFalseCharge : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(BestFalseCharge),
            player => new BestFalseCharge(player),
            CustomRoles.BestFalseCharge,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            69200,
            null,
            "bfc",
            "#a9d18e"
        );
    public BestFalseCharge(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref Color roleColor, ref string roleText)
    {
        if (!Is(seen) || !Player.IsAlive()) return;
        roleColor = Palette.CrewmateBlue;
        roleText = GetString("Crewmate");
    }
    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return;
        _ = new LateTask(() =>
        {
            if (Player.IsAlive()) SnrTools.Kill(Player, Player, CustomDeathReason.Suicide);
        }, 2f, "BestFalseCharge");
    }
}
