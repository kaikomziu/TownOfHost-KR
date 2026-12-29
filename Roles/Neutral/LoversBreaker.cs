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

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] 爆ぜ師。キルボタンでラバーズを爆破し、決めた数を爆破してラバーズが全滅すれば単独勝利。外すと自分が死ぬ。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class LoversBreaker : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(LoversBreaker),
            player => new LoversBreaker(player),
            CustomRoles.LoversBreaker,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            71800,
            SetupOptionItem,
            "lvb",
            "#cc0000",
            true
        );
    public LoversBreaker(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Count;
    private enum OptionName { LoversBreakerCount }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Count = IntegerOptionItem.Create(RoleInfo, 11, OptionName.LoversBreakerCount, new(1, 4, 1), 1, false)
            .SetValueFormat(OptionFormat.Players);
    }

    private int broken;

    public bool CanUseKillButton() => Player.IsAlive();
    public bool IsKiller => false;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (me, target) = info.AttemptTuple;
        if (!target.Is(CustomRoles.Lovers))
        {
            info.DoKill = false;
            PlayerState.GetByPlayerId(me.PlayerId).DeathReason = CustomDeathReason.Misfire;
            me.RpcMurderPlayer(me);
            return;
        }
        broken++;
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !player.IsAlive() || broken < Count.GetInt()) return;
        if (Main.AllAlivePlayerControls.Any(p => p.Is(CustomRoles.Lovers))) return;
        broken = 0;
        CustomWinnerHolder.ResetAndSetWinner(CustomWinner.LoversBreaker);
        CustomWinnerHolder.WinnerIds.Add(player.PlayerId);
    }
    public override string GetProgressText(bool comms = false) => Utils.ColorString(RoleInfo.RoleColor, $"({broken}/{Count.GetInt()})");
}
