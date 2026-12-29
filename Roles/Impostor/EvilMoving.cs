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

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] イビルムービング。ペットを撫でると場所を記録し、次に撫でるとそこへ飛ぶ。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class EvilMoving : PetAbilityRole, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(EvilMoving),
            player => new EvilMoving(player),
            CustomRoles.EvilMoving,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            70200,
            SetupOptionItem,
            "emv"
        );
    public EvilMoving(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private Vector2? marked;
    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool UseAbility()
    {
        if (!RoleTools.CanMove(Player)) return false;
        if (marked == null) { marked = Player.transform.position; Utils.NotifyRoles(SpecifySeer: Player); return false; }
        Player.RpcSnapToForced(marked.Value);
        return true;
    }
    public override string GetProgressText(bool comms = false) => marked == null ? "" : Utils.ColorString(RoleInfo.RoleColor, "⚑");
}
