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

/// <summary>[TOH-KR] ドアー。ペットを撫でると、今いる部屋のドアを閉めたり開けたりする。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Doorr : PetAbilityRole
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Doorr),
            player => new Doorr(player),
            CustomRoles.Doorr,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            68500,
            SetupOptionItem,
            "drr",
            "#8b5a2b"
        );
    public Doorr(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private readonly HashSet<SystemTypes> closed = new();
    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool UseAbility()
    {
        var room = Player.GetPlainShipRoom();
        if (room == null) return false;
        var doors = ShipStatus.Instance.AllDoors.Where(d => d.Room == room.RoomId).ToArray();
        if (doors.Length == 0) return false;
        if (closed.Remove(room.RoomId))
            foreach (var door in doors) door.SetDoorway(true);
        else
        {
            closed.Add(room.RoomId);
            ShipStatus.Instance.RpcCloseDoorsOfType(room.RoomId);
        }
        return true;
    }
    public override void OnStartMeeting() => closed.Clear();
}
