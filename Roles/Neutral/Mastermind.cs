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
/// [TOH-KR] 黒幕。タスクをすべて終えるとインポスターが 1 人分かる。終えた状態で生きていれば、試合の終わりに勝利を乗っ取る。
/// </summary>
public sealed class Mastermind : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Mastermind),
            player => new Mastermind(player),
            CustomRoles.Mastermind,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            73900,
            SetupOptionItem,
            "msm",
            "#6a4c93"
        );
    public Mastermind(PlayerControl player) : base(RoleInfo, player, () => HasTask.ForRecompute)
    { }

    private static void SetupOptionItem() { }
    private byte known = byte.MaxValue;

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask || known != byte.MaxValue || !Player.IsAlive() || !IsTaskFinished) return;
        var impostors = Main.AllAlivePlayerControls.Where(p => p.Is(CustomRoleTypes.Impostor)).ToArray();
        if (impostors.Length == 0) return;
        known = impostors[IRandom.Instance.Next(impostors.Length)].PlayerId;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public bool CanSteal() => Player.IsAlive() && IsTaskFinished;
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(known);
    }
    public override void ReceiveRPC(MessageReader reader) => known = reader.ReadByte();
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == known ? Utils.ColorString(Palette.ImpostorRed, "★") : "";
    }
}
