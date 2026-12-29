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

/// <summary>[TOH-KR] 冤罪師。キルボタンで相手に罪を着せて自分は死ぬ。その相手が期限内に追放されると単独勝利する。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class FalseCharges : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(FalseCharges),
            player => new FalseCharges(player),
            CustomRoles.FalseCharges,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            66800,
            SetupOptionItem,
            "fch",
            "#b5523b",
            true
        );
    public FalseCharges(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Limit;
    private enum OptionName { FalseChargesMeetings }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Limit = IntegerOptionItem.Create(RoleInfo, 11, OptionName.FalseChargesMeetings, new(1, 5, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private byte accusedId = byte.MaxValue;
    private int meetings;

    public bool CanUseKillButton() => Player.IsAlive() && accusedId == byte.MaxValue;
    public bool IsKiller => false;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        info.DoKill = false;
        if (accusedId != byte.MaxValue) return;
        accusedId = info.AttemptTarget.PlayerId;
        meetings = 0;
        _ = new LateTask(() =>
        {
            if (!Player.IsAlive()) return;
            PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Suicide;
            Player.RpcMurderPlayer(Player);
        }, 0.2f, "FalseCharges");
    }
    public override void OnStartMeeting() { if (accusedId != byte.MaxValue) meetings++; }
    public override void OnExileWrapUp(NetworkedPlayerInfo exiled, ref bool DecidedWinner)
    {
        if (!AmongUsClient.Instance.AmHost || exiled.PlayerId != accusedId || meetings > Limit.GetInt()) return;
        if (!DecidedWinner)
        {
            if (CustomWinnerHolder.WinnerTeam != CustomWinner.Default) return;
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.FalseCharges);
        }
        CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
        DecidedWinner = true;
    }
}
