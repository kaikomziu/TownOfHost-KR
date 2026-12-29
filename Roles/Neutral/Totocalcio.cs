using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] トトカルチョ。キルボタンで誰かに賭ける。自分が生きていて、賭けた相手が勝てば一緒に勝つ。
/// TownOfHost_L(元は TOH-Y)の仕様を参考に作り直した。
/// </summary>
public sealed class Totocalcio : RoleBase, IKiller, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Totocalcio),
            player => new Totocalcio(player),
            CustomRoles.Totocalcio,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            53000,
            SetupOptionItem,
            "to",
            "#7fc241",
            true
        );
    public Totocalcio(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { changes = ChangeCount.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem ChangeCount;
    private enum OptionName { TotocalcioChangeCount }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        ChangeCount = IntegerOptionItem.Create(RoleInfo, 11, OptionName.TotocalcioChangeCount, new(0, 10, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private byte betId = byte.MaxValue;
    private int changes;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(betId);
        sender.Writer.Write(changes);
    }
    public override void ReceiveRPC(MessageReader reader) => (betId, changes) = (reader.ReadByte(), reader.ReadInt32());

    // 賭けるだけでキルはしないので、相手の守りなどは動かさない
    public bool IsKiller => false;
    public bool CanUseKillButton() => Player.IsAlive() && (betId == byte.MaxValue || changes > 0);
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (killer, target) = info.AttemptTuple;
        info.DoKill = false;
        if (!CanUseKillButton() || target.PlayerId == betId) return;
        if (betId != byte.MaxValue) changes--;
        betId = target.PlayerId;
        SendRPC();
        Logger.Info($"{killer.GetNameWithRole()} が {target.GetNameWithRole()} に賭けた", "Totocalcio");
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    /// <summary>賭けが当たったか(ほかの勝者が決まった後に呼ぶ)</summary>
    public bool IsBetWon()
    {
        if (!Player.IsAlive() || betId == byte.MaxValue) return false;
        var target = Utils.GetPlayerById(betId);
        return CustomWinnerHolder.WinnerIds.Contains(betId)
            || (target != null && CustomWinnerHolder.WinnerRoles.Contains(target.GetCustomRole()));
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == betId ? Utils.ColorString(RoleInfo.RoleColor, "▲") : "";
    }
    public override string GetProgressText(bool comms = false)
        => betId == byte.MaxValue ? "" : Utils.ColorString(RoleInfo.RoleColor, $"({changes})");
}
