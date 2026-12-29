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

/// <summary>[TOH-KR] プテラノドン。昇降機の乗り場でペットを撫でると、向こう側へ飛び越える(Airship)。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Pteranodon : PetAbilityRole
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Pteranodon),
            player => new Pteranodon(player),
            CustomRoles.Pteranodon,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            68700,
            SetupOptionItem,
            "ptr",
            "#c27ba0"
        );
    public Pteranodon(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool UseAbility()
    {
        var platform = Object.FindObjectOfType<MovingPlatformBehaviour>();
        if (platform == null || !RoleTools.CanMove(Player)) return false;
        var parent = platform.transform.parent;
        Vector2 left = parent.TransformPoint(platform.LeftUsePosition), right = parent.TransformPoint(platform.RightUsePosition);
        var pos = Player.GetTruePosition();
        if (Vector2.Distance(pos, left) < 1.5f) Player.RpcSnapToForced(right);
        else if (Vector2.Distance(pos, right) < 1.5f) Player.RpcSnapToForced(left);
        else return false;
        return true;
    }
}
