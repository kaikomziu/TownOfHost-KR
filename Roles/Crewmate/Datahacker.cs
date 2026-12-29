using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] データハッカー。タスクが進むと敵の名前に印が出る。その少し前から、敵にも自分が知られる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Datahacker : RoleBase, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Datahacker),
            player => new Datahacker(player),
            CustomRoles.Datahacker,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            69300,
            SetupOptionItem,
            "dhk",
            "#1155cc"
        );
    public Datahacker(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Tasks;
    private static OptionItem Warn;
    private enum OptionName { DatahackerTasks, DatahackerWarn }
    private static void SetupOptionItem()
    {
        Tasks = IntegerOptionItem.Create(RoleInfo, 10, OptionName.DatahackerTasks, new(1, 15, 1), 4, false)
            .SetValueFormat(OptionFormat.Pieces);
        Warn = IntegerOptionItem.Create(RoleInfo, 11, OptionName.DatahackerWarn, new(0, 5, 1), 1, false)
            .SetValueFormat(OptionFormat.Pieces);
    }

    private int done;
    private bool Ready => done >= Tasks.GetInt();
    private bool Exposed => done >= Math.Max(1, Tasks.GetInt() - Warn.GetInt());
    private static bool IsEnemy(PlayerControl p) => p.Is(CustomRoleTypes.Impostor) || p.GetRoleClass() is IKiller { IsKiller: true } && p.Is(CustomRoleTypes.Neutral);

    public override void Add() => CustomRoleManager.MarkOthers.Add(Mark);
    public override bool OnCompleteTask()
    {
        done = MyTaskState.CompletedTasksCount;
        if (Exposed) Utils.NotifyRoles();
        return true;
    }
    private string Mark(PlayerControl seer, PlayerControl seen, bool isForMeeting)
    {
        seen ??= seer;
        if (seer == null || !Player.IsAlive()) return "";
        if (Is(seer) && Ready && IsEnemy(seen)) return Utils.ColorString(Palette.ImpostorRed, "●");
        if (!Is(seer) && Is(seen) && Exposed && IsEnemy(seer)) return Utils.ColorString(RoleInfo.RoleColor, "●");
        return "";
    }
}
