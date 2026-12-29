using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] 長老。1 回だけキルに耐える。</summary>
public sealed class Elder : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Elder),
            player => new Elder(player),
            CustomRoles.Elder,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            64500,
            null,
            "eld",
            "#c9b68b"
        );
    public Elder(PlayerControl player) : base(RoleInfo, player)
    { }

    private bool used;

    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || used) return true;
        used = true;
        info.CanKill = false;
        info.AttemptKiller.SetKillCooldown();
        return false;
    }
}
