using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] スタントマン。決まった回数まで、キルを防ぐ。本人には知らされない。SuperNewRoles の Stuntman から。
/// </summary>
public sealed class Stuntman : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Stuntman),
            player => new Stuntman(player),
            CustomRoles.Stuntman,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            43800,
            SetupOptionItem,
            "stm",
            "#e59a3c"
        );
    public Stuntman(PlayerControl player) : base(RoleInfo, player) => remaining = MaxGuard.GetInt();

    private static OptionItem MaxGuard;
    private enum OptionName { StuntmanGuardCount }
    private static void SetupOptionItem()
    {
        MaxGuard = IntegerOptionItem.Create(RoleInfo, 10, OptionName.StuntmanGuardCount, new(1, 10, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;

    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || remaining <= 0) return true;
        remaining--;
        Logger.Info($"{Player.GetNameWithRole()} がキルを防いだ(残り{remaining})", "Stuntman");
        // キルした側にだけ、守りの演出が出る
        info.AttemptKiller.SetKillCooldown();
        return false;
    }
}
