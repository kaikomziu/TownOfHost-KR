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

/// <summary>[TOH-KR] パブロフの飼い主。ペットを撫でて近くの人を犬にする。犬と一緒に生き残れば勝ち。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class PavlovsOwner : PetAbilityRole, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(PavlovsOwner),
            player => new PavlovsOwner(player),
            CustomRoles.PavlovsOwner,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            71600,
            SetupOptionItem,
            "pvo",
            "#f6b26b"
        );
    public PavlovsOwner(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool UseAbility()
    {
        if (Main.AllAlivePlayerControls.Any(p => p.Is(CustomRoles.PavlovsDog))) return false;
        var target = SnrTools.Nearest(Player, 1.8f, SnrTools.CanConvert);
        if (target == null) return false;
        SnrTools.Convert(target, CustomRoles.PavlovsDog);
        return true;
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.Is(CustomRoles.PavlovsDog) ? Utils.ColorString(RoleInfo.RoleColor, "♦") : "";
    }
}
