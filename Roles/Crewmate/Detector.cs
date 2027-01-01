using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 探知者。決まった数のタスクを終えると、人が死んだ時に画面が光り、死体の方向に矢印が出る。TownOfHost_Y の仕様を参考に作り直した。
/// </summary>
public sealed class Detector : RoleBase, IKillFlashSeeable
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Detector),
            player => new Detector(player),
            CustomRoles.Detector,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            74700,
            SetupOptionItem,
            "dtc",
            "#7700cc"
        );
    public Detector(PlayerControl player) : base(RoleInfo, player)
    {
        bodies.Clear();
        CustomRoleManager.OnMurderPlayerOthers.Add(OnMurderPlayerOthers);
    }

    private static OptionItem NeedTasks;
    private enum OptionName { DetectorNeedTasks }
    private static void SetupOptionItem()
    {
        NeedTasks = IntegerOptionItem.Create(RoleInfo, 10, OptionName.DetectorNeedTasks, new(0, 30, 1), 4, false)
            .SetValueFormat(OptionFormat.Pieces);
        Options.OverrideTasksData.Create(RoleInfo, 20);
    }

    private readonly Dictionary<byte, Vector2> bodies = new();
    private string arrows = "";

    private bool Ready => IsTaskFinished || MyTaskState.CompletedTasksCount >= NeedTasks.GetInt();
    public bool CheckKillFlash(MurderInfo info) => Ready;
    private void OnMurderPlayerOthers(MurderInfo info)
    {
        var target = info.AttemptTarget;
        if (Ready && target.PlayerId != Player.PlayerId) bodies[target.PlayerId] = target.transform.position;
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        bodies.Clear();
        arrows = "";
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        var next = !Player.IsAlive() ? "" : string.Concat(bodies.Values.Select(b => RoleTools.Arrow(Player.transform.position, b)));
        if (next == arrows) return;
        arrows = next;
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen) || arrows == "") return "";
        return Utils.ColorString(RoleInfo.RoleColor, arrows);
    }
}
