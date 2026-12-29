using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] セーフガード。タスクを終えるたびに、少しの間キルされない。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Safeguard : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Safeguard),
            player => new Safeguard(player),
            CustomRoles.Safeguard,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            61000,
            SetupOptionItem,
            "saf0",
            "#8ecae6"
        );
    public Safeguard(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem Duration;
    private enum OptionName { SafeguardDuration }
    private static void SetupOptionItem()
    {
        Duration = FloatOptionItem.Create(RoleInfo, 10, OptionName.SafeguardDuration, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private float until;
    public override bool OnCompleteTask()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return true;
        until = Time.time + Duration.GetFloat();
        return true;
    }
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || !(Time.time < until)) return true;
        info.CanKill = false;
        info.AttemptKiller.SetKillCooldown();
        return false;
    }

}
