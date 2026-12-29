using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] スペクター。生きているうちにタスクを終え、そのあと誰かにキルされると、最後の勝者に加わる。
/// EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Specter : RoleBase, IAdditionalWinner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Specter),
            player => new Specter(player),
            CustomRoles.Specter,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            53200,
            null,
            "spc",
            "#b8b8d1"
        );
    public Specter(PlayerControl player) : base(RoleInfo, player, () => HasTask.ForRecompute)
    { }

    private bool ready;

    public override void OnMurderPlayerAsTarget(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide || !IsTaskFinished) return;
        ready = true;
        Logger.Info($"{Player.GetNameWithRole()} が条件を達成", "Specter");
    }
    public bool CheckWin(ref CustomRoles winnerRole) => ready;
}
