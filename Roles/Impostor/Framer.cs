using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] フレーマー。キルボタン 1 回で相手に濡れ衣を着せ、2 回続けて押すとキルする。濡れ衣は次の会議が終わるまで続き、占いやシェリフからは人狼に見える。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Framer : RoleBase, IImpostor, IDoubleTrigger
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Framer),
            player => new Framer(player),
            CustomRoles.Framer,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            72400,
            SetupOptionItem,
            "frm"
        );
    public Framer(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Uses;
    private enum OptionName { FramerUses }
    private static void SetupOptionItem()
    {
        Uses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.FramerUses, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private static readonly HashSet<byte> framed = new();

    /// <summary>濡れ衣を着せられているか(ホストだけ)</summary>
    public static bool IsFramed(byte playerId) => framed.Contains(playerId);

    public override void Add()
    {
        framed.Clear();
        Player.AddDoubleTrigger();
    }
    public override void OnDestroy() => framed.Clear();
    public override void AfterMeetingTasks() => framed.Clear();

    public bool SingleAction(PlayerControl killer, PlayerControl target)
    {
        if (remaining <= 0) return false;
        remaining--;
        SendRPC();
        framed.Add(target.PlayerId);
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public bool DoubleAction(PlayerControl killer, PlayerControl target) => true;
    public bool NeedsDoubleTrigger(PlayerControl target)
        => remaining > 0 && !IsFramed(target.PlayerId) && !target.Is(CustomRoleTypes.Impostor);

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && IsFramed(seen.PlayerId) ? Utils.ColorString(Palette.ImpostorRed, "✗") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
}
