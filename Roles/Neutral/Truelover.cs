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

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] トゥルーラバー。キルボタンで選んだ相手とリア充になる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Truelover : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Truelover),
            player => new Truelover(player),
            CustomRoles.Truelover,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            66500,
            SetupOptionItem,
            "trl",
            "#ff9ad5",
            true,
            assignInfo: new RoleAssignInfo(CustomRoles.Truelover, CustomRoleTypes.Neutral)
            {
                IsInitiallyAssignableCallBack = () => !CustomRoles.Lovers.IsEnable()
            }
        );
    public Truelover(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public bool CanUseKillButton() => Player.IsAlive() && Main.LoversPlayers.Count == 0;
    public bool IsKiller => false;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (me, target) = info.AttemptTuple;
        info.DoKill = false;
        if (CanUseKillButton()) Cupid.MakeLovers(me, target);
    }
}
