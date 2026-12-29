using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] アムネジアック。死体を通報すると、会議を開かずにその人の役職になる。
/// 会議中ではないので、本人の画面の役職(キルやベントのボタン)は変えられない。引き継げない役職は近い役職になる。
/// 役職の案は Town of Us の Amnesiac から(コードは新しく作ったもの)。
/// </summary>
public sealed class Amnesiac : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Amnesiac),
            player => new Amnesiac(player),
            CustomRoles.Amnesiac,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            51100,
            null,
            "am",
            "#7fb3d5"
        );
    public Amnesiac(PlayerControl player)
    : base(RoleInfo, player, () => HasTask.False) { }

    /// <summary>死体が通報された時に呼ぶ(ホストだけ)。true なら会議を開かない</summary>
    public static bool BlockReport(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (reporter.GetRoleClass() is not Amnesiac) return false;
        var role = Inherit(PlayerState.GetByPlayerId(target.PlayerId).MainRole);
        Logger.Info($"{reporter.GetNameWithRole()} が {role} を引き継いだ", "Amnesiac");
        reporter.RpcSetCustomRole(role);
        reporter.KillFlash();
        Utils.SyncAllSettings();
        Utils.NotifyRoles(NoCache: true);
        return true;
    }
    private static CustomRoles Inherit(CustomRoles dead)
    {
        var info = dead.GetRoleInfo();
        var team = dead.GetCustomRoleTypes();
        if (team is CustomRoleTypes.Impostor or CustomRoleTypes.Madmate) return CustomRoles.Madmate;
        if (info != null && !info.IsDesyncImpostor && info.BaseRoleType() == RoleTypes.Crewmate && dead != CustomRoles.Amnesiac)
            return dead;
        return team == CustomRoleTypes.Neutral ? CustomRoles.Opportunist : CustomRoles.Crewmate;
    }
}
