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

namespace TownOfHost.Roles.Madmate;

/// <summary>[TOH-KR] マッドジェスター。タスクを全部終えて追放されると、インポスターの勝ちになる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class MadJester : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(MadJester),
            player => new MadJester(player),
            CustomRoles.MadJester,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Madmate,
            66400,
            null,
            "mjs",
            introSound: () => GetIntroSound(RoleTypes.Impostor)
        );
    public MadJester(PlayerControl player) : base(RoleInfo, player, () => HasTask.ForRecompute)
    { }

    public override void OnExileWrapUp(NetworkedPlayerInfo exiled, ref bool DecidedWinner)
    {
        if (!AmongUsClient.Instance.AmHost || Player.PlayerId != exiled.PlayerId || !IsTaskFinished) return;
        CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Impostor);
        DecidedWinner = true;
    }
}
