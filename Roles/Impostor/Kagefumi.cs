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
/// [TOH-KR] 影ふみ(TOH-KR のオリジナル役職)。相手の近くに合計で決まった時間いると「影を踏んだ」状態になる(1 人だけ)。そのあとは、変身ボタンからどこにいてもその人をキルできる。
/// </summary>
public sealed class Kagefumi : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Kagefumi),
            player => new Kagefumi(player),
            CustomRoles.Kagefumi,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            73000,
            SetupOptionItem,
            "kgf"
        );
    public Kagefumi(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem StepTime;
    private static OptionItem StepRange;
    private static OptionItem Cooldown;
    private enum OptionName { KagefumiStepTime, KagefumiStepRange }
    private static void SetupOptionItem()
    {
        StepTime = FloatOptionItem.Create(RoleInfo, 10, OptionName.KagefumiStepTime, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        StepRange = FloatOptionItem.Create(RoleInfo, 11, OptionName.KagefumiStepRange, new(0.5f, 3f, 0.25f), 1.5f, false);
        Cooldown = FloatOptionItem.Create(RoleInfo, 12, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    /// <summary>会議の直後は全員が固まっているので、数え始めるまで待つ秒数</summary>
    private const float Grace = 5f;
    /// <summary>相手ごとの、近くにいた合計時間</summary>
    private readonly Dictionary<byte, float> near = new();
    private byte stepped = byte.MaxValue;
    private float countFrom;
    private float lastTick;
    private int shownSeconds;

    public override void Add() => countFrom = Time.time + Grace;

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.ShapeshifterCooldown = Cooldown.GetFloat();
        AURoleOptions.ShapeshifterDuration = 1f;
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        var delta = Mathf.Min(0.2f, Time.time - lastTick);
        lastTick = Time.time;
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask || !Player.IsAlive()) return;
        if (stepped != byte.MaxValue)
        {
            var current = Utils.GetPlayerById(stepped);
            if (current == null || !current.IsAlive()) Reset(); // 先に死んだら、別の人の影を踏める
            return;
        }
        if (Time.time < countFrom || !RoleTools.CanMove(Player)) return;

        var position = Player.GetTruePosition();
        var best = 0f;
        foreach (var target in Main.AllAlivePlayerControls)
        {
            if (target.PlayerId == Player.PlayerId || target.Is(CustomRoleTypes.Impostor) || !RoleTools.CanMove(target)) continue;
            near.TryGetValue(target.PlayerId, out var total);
            if (Vector2.Distance(position, target.GetTruePosition()) <= StepRange.GetFloat())
            {
                total += delta;
                near[target.PlayerId] = total;
                if (total >= StepTime.GetFloat())
                {
                    stepped = target.PlayerId;
                    near.Clear();
                    SendRPC();
                    Player.RpcResetAbilityCooldown();
                    Utils.NotifyRoles(SpecifySeer: Player);
                    return;
                }
            }
            best = Mathf.Max(best, total);
        }
        // 表示は秒が変わった時だけ直す
        if ((int)best == shownSeconds) return;
        shownSeconds = (int)best;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }

    public override bool OnCheckShapeshift(PlayerControl target, ref bool animate)
    {
        animate = false;
        // 選んだ相手は関係なく、影を踏んだ人をキルする
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive()) return false;
        if (stepped == byte.MaxValue) return false;
        var victim = Utils.GetPlayerById(stepped);
        if (victim == null || !RoleTools.CanMove(victim)) return false; // ベントやはしごの中なら、少し待つ
        SnrTools.Kill(Player, victim, CustomDeathReason.ShadowStep);
        Reset();
        Player.RpcResetAbilityCooldown();
        Player.SetKillCooldown(); // 続けて普通のキルはできない
        return false;
    }

    private void Reset()
    {
        stepped = byte.MaxValue;
        near.Clear();
        shownSeconds = 0;
        SendRPC();
        if (!GameStates.IsMeeting) Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void AfterMeetingTasks()
    {
        countFrom = Time.time + Grace;
        Player.RpcResetAbilityCooldown();
    }

    private void SendRPC()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        using var sender = CreateSender();
        sender.Writer.Write(stepped);
        sender.Writer.Write(shownSeconds);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        stepped = reader.ReadByte();
        shownSeconds = reader.ReadInt32();
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == stepped ? Utils.ColorString(Palette.ImpostorRed, "◆") : "";
    }
    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen) || !Player.IsAlive() || stepped == byte.MaxValue) return "";
        return $"{GetString("KagefumiStepped")}:{ForkUtils.GetPlayerColor(stepped)}";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(Palette.ImpostorRed, stepped == byte.MaxValue ? $"({shownSeconds}/{(int)StepTime.GetFloat()})" : "(◆)");
    public override string GetAbilityButtonText() => GetString("KagefumiButton");
}
