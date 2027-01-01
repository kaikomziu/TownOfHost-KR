using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] シェフ。キルボタンで料理を配る(キルはしない)。生きている全員に配った状態で追放されると単独勝利、生き残ってゲームが終わると追加勝利。TownOfHost-K の仕様を参考に作り直した。
/// </summary>
public sealed class Chef : RoleBase, IKiller, IAdditionalWinner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Chef),
            player => new Chef(player),
            CustomRoles.Chef,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            75900,
            SetupOptionItem,
            "chf",
            "#c79b2c", true
        );
    public Chef(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private readonly HashSet<byte> served = new();

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(string.Join(",", served));
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        served.Clear();
        foreach (var s in reader.ReadString().Split(','))
            if (byte.TryParse(s, out var id)) served.Add(id);
    }

    public bool IsKiller => false;
    public bool CanUseKillButton() => Player.IsAlive();
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (chef, target) = info.AttemptTuple;
        info.DoKill = false;
        if (!served.Add(target.PlayerId)) return;
        SendRPC();
        chef.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    private (int done, int all) Count()
    {
        var others = Main.AllAlivePlayerControls.Where(p => p.PlayerId != Player.PlayerId && !p.Is(CustomRoles.GM)).ToArray();
        return (others.Count(p => served.Contains(p.PlayerId)), others.Length);
    }
    private bool AllServed { get { var (done, all) = Count(); return all > 0 && done == all; } }
    public bool CheckWin(ref CustomRoles winnerRole) => Player.IsAlive() && AllServed;
    public override void OnExileWrapUp(NetworkedPlayerInfo exiled, ref bool DecidedWinner)
    {
        if (!AmongUsClient.Instance.AmHost || DecidedWinner || exiled == null || exiled.PlayerId != Player.PlayerId || !AllServed) return;
        CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Chef);
        CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
        DecidedWinner = true;
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && served.Contains(seen.PlayerId) ? Utils.ColorString(RoleInfo.RoleColor, "▲") : "";
    }
    public override string GetProgressText(bool comms = false)
    {
        var (done, all) = Count();
        return Utils.ColorString(RoleInfo.RoleColor, $"({done}/{all})");
    }
}
