using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] 呪われし者。インポスターに襲われると、死なずにマッドメイトになる。</summary>
public sealed class Cursed : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Cursed),
            player => new Cursed(player),
            CustomRoles.Cursed,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            64600,
            null,
            "crs",
            "#a0527a"
        );
    public Cursed(PlayerControl player) : base(RoleInfo, player)
    { }

    private bool turning;

    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        var killer = info.AttemptKiller;
        if (info.IsSuicide || !killer.Is(CustomRoleTypes.Impostor)) return true;
        info.CanKill = false;
        killer.SetKillCooldown();
        if (turning) return false;
        turning = true;
        var player = Player;
        // この役職の処理が終わってから入れ替える
        _ = new LateTask(() =>
        {
            if (player == null || !player.IsAlive() || !player.Is(CustomRoles.Cursed)) return;
            player.RpcSetCustomRole(CustomRoles.Madmate);
            player.MarkDirtySettings();
            GameData.Instance.RecomputeTaskCounts();
            Utils.NotifyRoles();
        }, 0.2f, "Cursed");
        return false;
    }
}
