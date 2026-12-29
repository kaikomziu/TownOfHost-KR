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

/// <summary>[TOH-KR] シフトアクター。変身すると、変身した相手の役職がわかる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class ShiftActor : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(ShiftActor),
            player => new ShiftActor(player),
            CustomRoles.ShiftActor,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            69900,
            SetupOptionItem,
            "sfa"
        );
    public ShiftActor(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.ShapeshifterCooldown = Cooldown.GetFloat();
        AURoleOptions.ShapeshifterDuration = 10f;
    }
    public override void OnShapeshift(PlayerControl target)
    {
        if (!AmongUsClient.Instance.AmHost || Is(target)) return;
        RoleTools.Tell(Player, RoleTools.Title(RoleInfo), string.Format(GetString("ShiftActorResult"), RoleTools.Name(target.PlayerId), GetString(target.GetCustomRole().ToString())));
    }
}
