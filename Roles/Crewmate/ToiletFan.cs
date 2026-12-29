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

/// <summary>[TOH-KR] トイレファン。ペットを撫でると、ラウンジのトイレのドアを全部開ける(Airship)。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class ToiletFan : PetAbilityRole
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(ToiletFan),
            player => new ToiletFan(player),
            CustomRoles.ToiletFan,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            68600,
            SetupOptionItem,
            "tlf",
            "#6fa8dc"
        );
    public ToiletFan(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool UseAbility()
    {
        var doors = ShipStatus.Instance.AllDoors.Where(d => d.Room == SystemTypes.Lounge).ToArray();
        foreach (var door in doors) door.SetDoorway(true);
        return doors.Length > 0;
    }
}
