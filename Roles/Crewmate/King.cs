using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 君臨者。キルでは死なない。会議で決まった票が集まると追放され、死ぬとクルーが何人か道連れになる。
/// TownOfHost-Fun の仕様を参考に作り直した。
/// </summary>
public sealed class King : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(King),
            player => new King(player),
            CustomRoles.King,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            45300,
            SetupOptionItem,
            "kng",
            "#f2c94c"
        );
    public King(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem ExileVotes;
    private static OptionItem CrewDies;
    private enum OptionName { KingExileVotes, KingCrewDies }
    private static void SetupOptionItem()
    {
        ExileVotes = IntegerOptionItem.Create(RoleInfo, 10, OptionName.KingExileVotes, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Votes);
        CrewDies = IntegerOptionItem.Create(RoleInfo, 11, OptionName.KingCrewDies, new(0, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Players);
    }

    private bool punished;

    public int RequiredVotes => ExileVotes.GetInt();

    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide) return true;
        info.AttemptKiller.SetKillCooldown();
        return false;
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || punished || player.IsAlive()) return;
        punished = true;
        if (PlayerState.GetByPlayerId(Player.PlayerId).DeathReason == CustomDeathReason.Disconnected) return;
        var crew = Main.AllAlivePlayerControls
            .Where(p => p.PlayerId != Player.PlayerId && p.Is(CustomRoleTypes.Crewmate) && !p.Is(CustomRoles.GM))
            .OrderBy(_ => IRandom.Instance.Next(1000))
            .Take(CrewDies.GetInt())
            .ToArray();
        _ = new LateTask(() =>
        {
            if (!GameStates.IsInTask) return;
            foreach (var p in crew.Where(p => p != null && p.IsAlive()))
            {
                PlayerState.GetByPlayerId(p.PlayerId).DeathReason = CustomDeathReason.Execution;
                p.SetRealKiller(Player);
                p.RpcMurderPlayer(p);
            }
        }, 3f, "King");
    }
    public override void OverrideDisplayRoleNameAsSeen(PlayerControl seer, ref bool enabled, ref Color roleColor, ref string roleText)
    {
        if (seer.Is(CustomRoleTypes.Crewmate)) enabled = true;
    }
}
