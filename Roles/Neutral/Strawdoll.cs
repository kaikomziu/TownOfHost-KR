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
/// [TOH-KR] わら人形。キルボタンで対象を選び、能力ボタンで対象の姿になる。その姿でキルされると、代わりに対象が死ぬ。決まった回数で単独勝利。本物に近づかれると死ぬ。TownOfHost-K の仕様を参考に作り直した。
/// </summary>
public sealed class Strawdoll : RoleBase, IKiller, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Strawdoll),
            player => new Strawdoll(player),
            CustomRoles.Strawdoll,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Neutral,
            76100,
            SetupOptionItem,
            "sdl",
            "#7b4122", true
        );
    public Strawdoll(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static OptionItem AbilityCooldown;
    private static OptionItem WinCount;
    private static OptionItem Distance;
    private enum OptionName { StrawdollAbilityCooldown, StrawdollWinCount, StrawdollDistance }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        AbilityCooldown = FloatOptionItem.Create(RoleInfo, 11, OptionName.StrawdollAbilityCooldown, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        WinCount = IntegerOptionItem.Create(RoleInfo, 12, OptionName.StrawdollWinCount, new(1, 10, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
        Distance = FloatOptionItem.Create(RoleInfo, 13, OptionName.StrawdollDistance, new(0f, 3f, 0.5f), 0.5f, false)
            .SetValueFormat(OptionFormat.Multiplier);
    }

    private byte targetId = byte.MaxValue;
    private bool disguised;
    private float grace;
    private int count;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(targetId);
        sender.Writer.Write(count);
    }
    public override void ReceiveRPC(MessageReader reader) => (targetId, count) = (reader.ReadByte(), reader.ReadInt32());

    public bool IsKiller => false;
    public bool CanUseKillButton() => Player.IsAlive() && targetId == byte.MaxValue;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt)
    {
        opt.SetVision(false);
        AURoleOptions.PhantomCooldown = AbilityCooldown.GetFloat();
    }
    public override string GetAbilityButtonText() => GetString("StrawdollButton");

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (doll, target) = info.AttemptTuple;
        info.DoKill = false;
        if (targetId != byte.MaxValue) return;
        targetId = target.PlayerId;
        SendRPC();
        doll.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || disguised || !RoleTools.CanMove(Player)) return;
        var target = Utils.GetPlayerById(targetId);
        if (target == null || !target.IsAlive()) return;
        ResetCooldown = true;
        disguised = true;
        grace = 3f;
        _ = new LateTask(() =>
        {
            if (disguised && GameStates.IsInTask && Player.IsAlive()) Player.RpcShapeshift(target, true);
        }, 0.3f, "Strawdoll");
    }
    private void Revert()
    {
        if (disguised && Player.IsAlive()) Player.RpcShapeshift(Player, false);
        disguised = false;
        targetId = byte.MaxValue;
        SendRPC();
    }
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || !disguised) return true;
        var target = Utils.GetPlayerById(targetId);
        if (target == null || !target.IsAlive()) return true;
        var killer = info.AttemptKiller;
        // 自分の代わりに、本物を呼び寄せて倒させる
        target.RpcSnapToForced(Player.transform.position);
        killer.SetKillCooldown();
        Revert();
        count++;
        SendRPC();
        _ = new LateTask(() =>
        {
            if (!target.IsAlive()) return;
            SnrTools.Kill(killer.PlayerId == target.PlayerId ? Player : killer, target, CustomDeathReason.Spell);
            if (count < WinCount.GetInt()) return;
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Strawdoll);
            CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
        }, 0.2f, "StrawdollCurse");
        return false;
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask || !disguised || !Player.IsAlive()) return;
        // 姿を変えた直後は、対象がすぐそばにいるので待つ
        if (grace > 0f) { grace -= Time.fixedDeltaTime; return; }
        var target = Utils.GetPlayerById(targetId);
        if (target == null || !target.IsAlive()) { Revert(); return; }
        if (Distance.GetFloat() <= 0f || Vector2.Distance(Player.GetTruePosition(), target.GetTruePosition()) >= Distance.GetFloat()) return;
        Revert();
        PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Spell;
        Player.RpcMurderPlayer(Player);
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (AmongUsClient.Instance.AmHost) Revert();
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == targetId ? Utils.ColorString(RoleInfo.RoleColor, "★") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(RoleInfo.RoleColor, $"({count}/{WinCount.GetInt()})");
}
