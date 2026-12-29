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
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] 選挙管理委員。会議で誰が誰に投票したかがわかる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class ElectionCommissioner : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(ElectionCommissioner),
            player => new ElectionCommissioner(player),
            CustomRoles.ElectionCommissioner,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            65400,
            null,
            "elc",
            "#9ad1a0"
        );
    public ElectionCommissioner(PlayerControl player) : base(RoleInfo, player)
    { }

    public override (byte? votedForId, int? numVotes, bool doVote) ModifyVote(byte voterId, byte sourceVotedForId, bool isIntentional)
    {
        var result = base.ModifyVote(voterId, sourceVotedForId, isIntentional);
        if (AmongUsClient.Instance.AmHost && isIntentional && voterId != Player.PlayerId && Player.IsAlive())
        {
            var to = Utils.GetPlayerById(sourceVotedForId) == null ? GetString("ElectionSkip") : RoleTools.Name(sourceVotedForId);
            RoleTools.Tell(Player, RoleTools.Title(RoleInfo), $"{RoleTools.Name(voterId)} → {to}");
        }
        return result;
    }
}
