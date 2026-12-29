using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System.Collections.Generic;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] コンソート。キルボタン 1 回で相手をしばらく妨害し(キル・ベント・通報ができない)、2 回続けて押すとキルする。
/// EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Consort : RoleBase, IImpostor, IDoubleTrigger
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Consort),
            player => new Consort(player),
            CustomRoles.Consort,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            47400,
            SetupOptionItem,
            "cst"
        );
    public Consort(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Uses;
    private static OptionItem Duration;
    private enum OptionName { ConsortUses, ConsortDuration }
    private static void SetupOptionItem()
    {
        Uses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.ConsortUses, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.ConsortDuration, new(5f, 60f, 5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private int remaining;
    private static readonly Dictionary<byte, float> blockedUntil = new();

    /// <summary>いま妨害されているか(ホストだけ)</summary>
    public static bool IsBlocked(byte playerId) => blockedUntil.TryGetValue(playerId, out var until) && Time.time < until;

    public override void Add()
    {
        blockedUntil.Clear();
        Player.AddDoubleTrigger();
    }
    public override void OnStartMeeting() => blockedUntil.Clear();
    public override void OnDestroy() => blockedUntil.Clear();

    public bool SingleAction(PlayerControl killer, PlayerControl target)
    {
        if (remaining <= 0) return false;
        remaining--;
        SendRPC();
        blockedUntil[target.PlayerId] = Time.time + Duration.GetFloat();
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public bool DoubleAction(PlayerControl killer, PlayerControl target) => true;
    public bool NeedsDoubleTrigger(PlayerControl target) => remaining > 0 && !IsBlocked(target.PlayerId);

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
}
