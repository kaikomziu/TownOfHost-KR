using AmongUs.GameOptions;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] マグロ。立ち止まると死ぬ。ゲーム終了まで生き残れば勝ち。SuperNewRoles の Tuna から。
/// 会議のあと(と開始時)は、一度動くまで数えない。
/// </summary>
public sealed class Tuna : RoleBase, IAdditionalWinner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Tuna),
            player => new Tuna(player),
            CustomRoles.Tuna,
            () => OptionCanVent.GetBool() ? RoleTypes.Engineer : RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            52100,
            SetupOptionItem,
            "tun",
            "#00ffff"
        );
    public Tuna(PlayerControl player) : base(RoleInfo, player, () => HasTask.False) { }

    private static OptionItem StopTimeLimit;
    private static OptionItem SoloWin;
    private static OptionItem OptionCanVent;
    private enum OptionName { TunaStopTimeLimit, TunaSoloWin }
    private static void SetupOptionItem()
    {
        StopTimeLimit = FloatOptionItem.Create(RoleInfo, 10, OptionName.TunaStopTimeLimit, new(1f, 3f, 0.5f), 2f, false)
            .SetValueFormat(OptionFormat.Seconds);
        SoloWin = BooleanOptionItem.Create(RoleInfo, 11, OptionName.TunaSoloWin, false, false);
        OptionCanVent = BooleanOptionItem.Create(RoleInfo, 12, GeneralOption.CanVent, false, false);
    }

    private Vector2 lastPosition;
    private float stopped;
    private bool started;
    private bool watching;

    public override void OnStartMeeting() => watching = false;
    public override void AfterMeetingTasks() => watching = false;
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return;
        Vector2 position = Player.transform.position;
        if (!watching)
        {
            watching = true;
            started = false;
            stopped = 0f;
            lastPosition = position;
            return;
        }
        var distance = Vector2.Distance(position, lastPosition);
        lastPosition = position;
        // 大きく飛んだ時(移動させられた・出現した)と、動けない間は数え直す
        if (distance > 2f || !RoleTools.CanMove(Player) || Pelican.IsSwallowed(Player.PlayerId))
        {
            started = false;
            stopped = 0f;
            return;
        }
        if (distance > 0.001f)
        {
            started = true;
            stopped = 0f;
            return;
        }
        if (!started) return;
        stopped += Time.fixedDeltaTime;
        if (stopped < StopTimeLimit.GetFloat()) return;
        Logger.Info($"{Player.GetNameWithRole()} が止まったので死亡", "Tuna");
        watching = false;
        PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Suicide;
        Player.RpcMurderPlayer(Player);
    }

    public bool IsSoloWinner() => SoloWin.GetBool() && Player.IsAlive();
    public bool CheckWin(ref CustomRoles winnerRole)
        => !SoloWin.GetBool() && Player.IsAlive();
}
