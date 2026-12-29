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

/// <summary>[TOH-KR] サイドキック。ジャッカルが作る。ジャッカルが全員死ぬと、ペットを撫でてキルできるようになる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Sidekick : PetAbilityRole
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Sidekick),
            player => new Sidekick(player),
            CustomRoles.Sidekick,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            71500,
            SetupOptionItem,
            "sik",
            "#00b4eb",
            countType: CountTypes.Jackal,
            assignInfo: new RoleAssignInfo(CustomRoles.Sidekick, CustomRoleTypes.Neutral) { IsInitiallyAssignableCallBack = () => false }
        );
    public Sidekick(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    protected override float CooldownSeconds => Cooldown.GetFloat();
    private static bool JackalAlive => Main.AllAlivePlayerControls.Any(p => p.Is(CustomRoles.Jackal));
    protected override bool CanUsePet => !JackalAlive;
    protected override bool UseAbility()
    {
        var target = SnrTools.Nearest(Player, 1.5f);
        return target != null && CustomRoleManager.OnCheckMurder(Player, target);
    }
}
