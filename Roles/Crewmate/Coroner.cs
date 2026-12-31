using AmongUs.GameOptions;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 検視官。死体を自分で通報すると、倒されてからの秒数と、通常のキルかどうかが本人にだけ届く。
/// </summary>
public sealed class Coroner : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Coroner),
            player => new Coroner(player),
            CustomRoles.Coroner,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            74200,
            null,
            "cor",
            "#5fbfa8"
        );
    public Coroner(PlayerControl player) : base(RoleInfo, player) { }

    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        // 緊急招集(target が無い)や、ほかの人の通報では何も届かない
        if (!AmongUsClient.Instance.AmHost || target == null || reporter.PlayerId != Player.PlayerId) return;
        if (!DeathClock.TryGetSecondsAgo(target.PlayerId, out var seconds)) return;

        var normal = PlayerState.GetByPlayerId(target.PlayerId).DeathReason == CustomDeathReason.Kill;
        var text = string.Format(GetString("CoronerResult"),
            RoleTools.Name(target.PlayerId),
            Mathf.RoundToInt(seconds),
            GetString(normal ? "CoronerNormalKill" : "CoronerOtherCause"));
        MeetingMessages.Enqueue(Player.PlayerId, text, RoleTools.Title(RoleInfo));
    }
}
