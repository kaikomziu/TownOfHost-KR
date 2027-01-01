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
/// [TOH-KR] タスク管理者。クルー全員の終えたタスクの数が分かる。TownOfHost_Y の仕様を参考に作り直した。
/// </summary>
public sealed class TaskManager : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(TaskManager),
            player => new TaskManager(player),
            CustomRoles.TaskManager,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            74800,
            SetupOptionItem,
            "tkm",
            "#80ffdd"
        );
    public TaskManager(PlayerControl player) : base(RoleInfo, player) { }

    private static OptionItem AlwaysSee;
    private enum OptionName { TaskManagerAlwaysSee }
    private static void SetupOptionItem()
    {
        AlwaysSee = BooleanOptionItem.Create(RoleInfo, 10, OptionName.TaskManagerAlwaysSee, true, false);
        Options.OverrideTasksData.Create(RoleInfo, 20);
    }

    private int last = -1;

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask || !AlwaysSee.GetBool()) return;
        var done = GameData.Instance.CompletedTasks;
        if (done == last) return;
        last = done;
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (!Is(seer) || !Is(seen)) return "";
        var visible = (isForMeeting || !Player.IsAlive() || AlwaysSee.GetBool()) && !Utils.IsActive(SystemTypes.Comms);
        var done = visible ? GameData.Instance.CompletedTasks.ToString() : "?";
        return Utils.ColorString(RoleInfo.RoleColor, $"({done}/{GameData.Instance.TotalTasks})");
    }
}
