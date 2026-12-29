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

/// <summary>[TOH-KR] 盗賊。殺す力を持つ相手をキルすると、その陣営と一緒に勝てる。そうでない相手を狙うと自分が死ぬ。 TheOtherRoles(-GM) の仕様を参考に作り直した。</summary>
public sealed class Thief : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Thief),
            player => new Thief(player),
            CustomRoles.Thief,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            68200,
            SetupOptionItem,
            "thf",
            "#76a86b",
            true
        );
    public Thief(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    // 盗んだ勝ち筋。null ならまだ盗んでいない
    private CustomRoles? stolen;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write((int)(stolen ?? CustomRoles.NotAssigned));
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        var role = (CustomRoles)reader.ReadInt32();
        stolen = role == CustomRoles.NotAssigned ? null : role;
    }

    public bool CanUseKillButton() => Player.IsAlive() && stolen != CustomRoles.Sheriff;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide || stolen != null) return;
        var target = info.AttemptTarget;
        var role = target.GetCustomRole();
        if (target.Is(CustomRoleTypes.Impostor) || role == CustomRoles.Sheriff || target.GetRoleClass() is IKiller { IsKiller: true })
        {
            stolen = role;
            SendRPC();
            Utils.NotifyRoles(SpecifySeer: Player);
            return;
        }
        info.DoKill = false;
        PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Misfire;
        Player.RpcMurderPlayer(Player);
    }
    /// <summary>盗んだ相手の陣営が勝ったか(ほかの勝者が決まった後に呼ぶ)</summary>
    public bool IsStolenWon()
    {
        if (stolen is not CustomRoles role || !Player.IsAlive()) return false;
        if (role == CustomRoles.Sheriff) return CustomWinnerHolder.WinnerTeam == CustomWinner.Crewmate;
        if (role.IsImpostor()) return CustomWinnerHolder.WinnerTeam == CustomWinner.Impostor;
        return (int)CustomWinnerHolder.WinnerTeam == (int)role;
    }
    public override string GetProgressText(bool comms = false)
        => stolen is CustomRoles role ? Utils.ColorString(Utils.GetRoleColor(role), $"[{GetString(role.ToString())}]") : "";
}
