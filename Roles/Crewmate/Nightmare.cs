using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] ナイトメア。停電中はキルされない。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Nightmare : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Nightmare),
            player => new Nightmare(player),
            CustomRoles.Nightmare,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            46900,
            null,
            "ngm",
            "#6c5ce7"
        );
    public Nightmare(PlayerControl player) : base(RoleInfo, player)
    { }

    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || !Utils.IsActive(SystemTypes.Electrical)) return true;
        info.CanKill = false;
        info.AttemptKiller.SetKillCooldown();
        return false;
    }
}
