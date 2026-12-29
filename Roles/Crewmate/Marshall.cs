using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] マーシャル。タスクを全部終えると、クルーに正体が伝わる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Marshall : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Marshall),
            player => new Marshall(player),
            CustomRoles.Marshall,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            61700,
            null,
            "mar7",
            "#f4d35e"
        );
    public Marshall(PlayerControl player) : base(RoleInfo, player)
    { }
    public override void Add() => CustomRoleManager.MarkOthers.Add(Mark);
    public override void OnDestroy() => CustomRoleManager.MarkOthers.Remove(Mark);
    public override bool OnCompleteTask()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return true;
        _ = new LateTask(() => Utils.NotifyRoles(), 0.5f, "Marshall");
        return true;
    }
    private string Mark(PlayerControl seer, PlayerControl seen, bool isForMeeting)
    {
        seen ??= seer;
        return seen.PlayerId == Player.PlayerId && !Is(seer) && seer.Is(CustomRoleTypes.Crewmate) && IsTaskFinished
            ? Utils.ColorString(RoleInfo.RoleColor, "★") : "";
    }
}
