using AmongUs.GameOptions;
using UnityEngine;
using TownOfHost.Roles.Core;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] 神。全員の役職が見える。ゲーム終了まで生き残ると、勝利を横取りする。SuperNewRoles の God から。
/// </summary>
public sealed class God : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(God),
            player => new God(player),
            CustomRoles.God,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            52000,
            SetupOptionItem,
            "god",
            "#ffea04"
        );
    public God(PlayerControl player)
    : base(RoleInfo, player, () => NeedTask.GetBool() ? HasTask.ForRecompute : HasTask.False)
    { }

    private static OptionItem NeedTask;
    private static OptionItem CannotReport;
    private static OptionItem CannotButton;
    private enum OptionName { GodNeededTask, GodCannotUseReportButton, GodCannotUseEmergencyButton }
    private static void SetupOptionItem()
    {
        NeedTask = BooleanOptionItem.Create(RoleInfo, 10, OptionName.GodNeededTask, false, false);
        CannotReport = BooleanOptionItem.Create(RoleInfo, 11, OptionName.GodCannotUseReportButton, true, false);
        CannotButton = BooleanOptionItem.Create(RoleInfo, 12, OptionName.GodCannotUseEmergencyButton, true, false);
    }

    /// <summary>通報・緊急ボタンを止めるなら true(ホストだけ)</summary>
    public static bool BlockReport(PlayerControl reporter, NetworkedPlayerInfo target)
        => reporter.GetRoleClass() is God && (target == null ? CannotButton : CannotReport).GetBool();

    /// <summary>横取り勝利できる状態か</summary>
    public bool CanSteal() => Player.IsAlive() && (!NeedTask.GetBool() || Player.GetPlayerTaskState().IsTaskFinished);

    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref Color roleColor, ref string roleText)
        => enabled = true;
}
