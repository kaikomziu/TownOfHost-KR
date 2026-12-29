using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] ガーディアン。タスクを全部終えると、キルされなくなる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Guardian : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Guardian),
            player => new Guardian(player),
            CustomRoles.Guardian,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            61100,
            null,
            "gua1",
            "#2a9d8f"
        );
    public Guardian(PlayerControl player) : base(RoleInfo, player)
    { }
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || !(IsTaskFinished)) return true;
        info.CanKill = false;
        info.AttemptKiller.SetKillCooldown();
        return false;
    }

}
