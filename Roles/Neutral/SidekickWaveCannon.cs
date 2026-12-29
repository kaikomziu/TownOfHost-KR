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

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] 波動砲サイドキック。ジャッカル波動砲が作る。ペットを撫でると波動砲を撃つ。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class SidekickWaveCannon : PetAbilityRole
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SidekickWaveCannon),
            player => new SidekickWaveCannon(player),
            CustomRoles.SidekickWaveCannon,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            72200,
            SetupOptionItem,
            "swc",
            "#00b4eb",
            countType: CountTypes.Jackal,
            assignInfo: new RoleAssignInfo(CustomRoles.SidekickWaveCannon, CustomRoleTypes.Neutral) { IsInitiallyAssignableCallBack = () => false }
        );
    public SidekickWaveCannon(PlayerControl player) : base(RoleInfo, player)
    => beam = new(player, target => !target.Is(CustomRoles.Jackal) && !target.Is(CustomRoles.JackalWaveCannon));

    private static OptionItem Cooldown;
    private static OptionItem Charge;
    private enum OptionName { WaveCannonChargeTime }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Charge = FloatOptionItem.Create(RoleInfo, 11, OptionName.WaveCannonChargeTime, new(0.5f, 15f, 0.5f), 3f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private readonly WaveCannonBeam beam;
    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool UseAbility() => beam.TryStart(Charge.GetFloat());
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (AmongUsClient.Instance.AmHost) beam.Tick();
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target) => beam.Cancel();
    public override void OnStartMeeting() => beam.Cancel();
}
