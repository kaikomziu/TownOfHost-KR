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

/// <summary>[TOH-KR] フリーター。キルボタンで就職先を選び、就職先が勝てば一緒に勝つ。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class PartTimer : RoleBase, IKiller, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(PartTimer),
            player => new PartTimer(player),
            CustomRoles.PartTimer,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            67100,
            SetupOptionItem,
            "ptm",
            "#7fc47f",
            true
        );
    public PartTimer(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private byte employerId = byte.MaxValue;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(employerId);
    }
    public override void ReceiveRPC(MessageReader reader) => employerId = reader.ReadByte();

    public bool CanUseKillButton() => Player.IsAlive() && employerId == byte.MaxValue;
    public bool IsKiller => false;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        info.DoKill = false;
        if (employerId != byte.MaxValue) return;
        employerId = info.AttemptTarget.PlayerId;
        SendRPC();
        info.AttemptKiller.RpcProtectedMurderPlayer(info.AttemptTarget);
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    /// <summary>就職先が勝ったか(ほかの勝者が決まった後に呼ぶ)</summary>
    public bool IsEmployerWon()
    {
        var employer = Utils.GetPlayerById(employerId);
        return Player.IsAlive() && employer != null
            && (CustomWinnerHolder.WinnerIds.Contains(employerId) || CustomWinnerHolder.WinnerRoles.Contains(employer.GetCustomRole()));
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == employerId ? Utils.ColorString(RoleInfo.RoleColor, "¥") : "";
    }
}
