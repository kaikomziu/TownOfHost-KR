using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] ワーカホリック。自分のタスクをすべて終わらせると単独勝利。TownOfHost_L(元は TOH-Y)の仕様を参考に作り直した。
/// </summary>
public sealed class Workaholic : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Workaholic),
            player => new Workaholic(player),
            CustomRoles.Workaholic,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Neutral,
            52800,
            SetupOptionItem,
            "wk",
            "#8b7cf0"
        );
    public Workaholic(PlayerControl player) : base(RoleInfo, player, () => HasTask.ForRecompute)
    { }

    private static OptionItem SeenByAll;
    private static OptionItem WinAfterDeath;
    private enum OptionName { WorkaholicSeenByAll, WorkaholicWinAfterDeath }
    private static void SetupOptionItem()
    {
        SeenByAll = BooleanOptionItem.Create(RoleInfo, 10, OptionName.WorkaholicSeenByAll, true, false);
        WinAfterDeath = BooleanOptionItem.Create(RoleInfo, 11, OptionName.WorkaholicWinAfterDeath, true, false);
        // 20〜23 はタスク数の上書き
        Options.OverrideTasksData.Create(RoleInfo, 20);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = 0;
        AURoleOptions.EngineerInVentMaxTime = 0;
    }
    public override bool OnCompleteTask()
    {
        if (AmongUsClient.Instance.AmHost && IsTaskFinished && (Player.IsAlive() || WinAfterDeath.GetBool())
            && CustomWinnerHolder.WinnerTeam == CustomWinner.Default)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Workaholic);
            CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
        }
        return true;
    }
    public override void OverrideDisplayRoleNameAsSeen(PlayerControl seer, ref bool enabled, ref Color roleColor, ref string roleText)
    {
        if (SeenByAll.GetBool()) enabled = true;
    }
}
