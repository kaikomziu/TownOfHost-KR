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

/// <summary>[TOH-KR] パブロフの犬。ペットを撫でてキルする。飼い主が死ぬとキルクールが半分になるが、60 秒キルしないと死ぬ。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class PavlovsDog : PetAbilityRole
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(PavlovsDog),
            player => new PavlovsDog(player),
            CustomRoles.PavlovsDog,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            71700,
            SetupOptionItem,
            "pvd",
            "#f6b26b",
            countType: CountTypes.Pavlov,
            assignInfo: new RoleAssignInfo(CustomRoles.PavlovsDog, CustomRoleTypes.Neutral) { IsInitiallyAssignableCallBack = () => false }
        );
    public PavlovsDog(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private float hunger;
    private static bool OwnerAlive => Main.AllAlivePlayerControls.Any(p => p.Is(CustomRoles.PavlovsOwner));
    protected override float CooldownSeconds => OwnerAlive ? Cooldown.GetFloat() : Cooldown.GetFloat() / 2f;
    protected override bool UseAbility()
    {
        var target = SnrTools.Nearest(Player, 1.5f, p => !p.Is(CustomRoles.PavlovsOwner));
        if (target == null || !CustomRoleManager.OnCheckMurder(Player, target)) return false;
        hunger = 0f;
        return true;
    }
    public override void AfterMeetingTasks() { base.AfterMeetingTasks(); hunger = 0f; }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !player.IsAlive() || OwnerAlive) return;
        hunger += Time.fixedDeltaTime;
        if (hunger < 60f) return;
        hunger = 0f;
        SnrTools.Kill(player, player, CustomDeathReason.Suicide);
    }
}
