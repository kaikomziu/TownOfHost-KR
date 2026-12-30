using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] トランスポーザー。変身の画面で 2 人を順に選ぶと、その 2 人の姿と名前がしばらく入れ替わる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Transposer : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Transposer),
            player => new Transposer(player),
            CustomRoles.Transposer,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            72500,
            SetupOptionItem,
            "tps"
        );
    public Transposer(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private static OptionItem Uses;
    private enum OptionName { TransposerDuration, TransposerUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.TransposerDuration, new(5f, 120f, 5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 12, OptionName.TransposerUses, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private byte first = byte.MaxValue;
    private byte[] swapped;
    private int serial;

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.ShapeshifterCooldown = 1f; // 2 人選ぶので短くする。使ったあとの待ち時間は自分で数える
        AURoleOptions.ShapeshifterDuration = 1f;
    }
    private float readyAt;

    public override bool OnCheckShapeshift(PlayerControl target, ref bool animate)
    {
        animate = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive()) return false;
        if (target.PlayerId == Player.PlayerId || !target.IsAlive()) return false;
        if (remaining <= 0 || swapped != null || Time.time < readyAt) return false;

        var one = first == byte.MaxValue ? null : Utils.GetPlayerById(first);
        if (one == null || !one.IsAlive())
        {
            first = target.PlayerId;
            Player.RpcResetAbilityCooldown();
            Utils.NotifyRoles(SpecifySeer: Player);
            return false;
        }
        if (one.PlayerId == target.PlayerId) return false;

        first = byte.MaxValue;
        remaining--;
        SendRPC();
        swapped = new[] { one.PlayerId, target.PlayerId };
        Look(one, target);
        Look(target, one);
        Player.RpcResetAbilityCooldown();
        var current = ++serial;
        _ = new LateTask(() => { if (current == serial) Restore(); }, Duration.GetFloat(), "Transposer");
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }

    /// <summary>who の姿を as の姿にする(who == as なら元に戻る)</summary>
    private static void Look(PlayerControl who, PlayerControl appearance)
    {
        // 変身中の扱いにしておくと、役職側の変身処理は呼ばれない
        Main.CheckShapeshift[who.PlayerId] = who.PlayerId != appearance.PlayerId;
        who.Shapeshift(appearance, false);
        var writer = AmongUsClient.Instance.StartRpcImmediately(who.NetId, (byte)RpcCalls.Shapeshift, SendOption.Reliable);
        writer.WriteNetObject(appearance);
        writer.Write(false);
        AmongUsClient.Instance.FinishRpcImmediately(writer);
    }
    private void Restore()
    {
        serial++;
        if (swapped == null) return;
        foreach (var id in swapped)
        {
            var pc = Utils.GetPlayerById(id);
            if (pc != null && pc.IsAlive()) Look(pc, pc);
        }
        swapped = null;
        readyAt = Time.time + Cooldown.GetFloat();
        _ = new LateTask(() => Utils.NotifyRoles(NoCache: true), 1.2f, "TransposerNotify");
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        first = byte.MaxValue;
        Restore();
    }
    public override void AfterMeetingTasks() => readyAt = 0f;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen) || !Player.IsAlive() || first == byte.MaxValue) return "";
        return $"{GetString("TransposerFirst")}:{ForkUtils.GetPlayerColor(first)}";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
    public override string GetAbilityButtonText() => GetString("TransposerButton");
}
