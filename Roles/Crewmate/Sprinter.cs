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

/// <summary>[TOH-KR] 短距離走者。ベントを使うと、少しの間足が速くなる。 TheOtherRoles(-GM) の仕様を参考に作り直した。</summary>
public sealed class Sprinter : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Sprinter),
            player => new Sprinter(player),
            CustomRoles.Sprinter,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            67800,
            SetupOptionItem,
            "spr",
            "#8080ff"
        );
    public Sprinter(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private static OptionItem Multiplier;
    private enum OptionName { SprinterDuration, SprinterSpeed }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.SprinterDuration, new(2.5f, 30f, 2.5f), 8f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Multiplier = FloatOptionItem.Create(RoleInfo, 12, OptionName.SprinterSpeed, new(1.25f, 3f, 0.25f), 1.75f, false)
            .SetValueFormat(OptionFormat.Multiplier);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (AmongUsClient.Instance.AmHost && Player.IsAlive()) SpeedEffect.AddFor(Player, Multiplier.GetFloat(), Duration.GetFloat());
        return false;
    }
}
