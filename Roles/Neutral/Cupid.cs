using System;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] キューピット。キルボタンで2人を選ぶとリア充になる。そのリア充が勝つと一緒に勝つ。
/// 制限時間内に作れないと自殺する。SuperNewRoles の Cupid(SHR 版)から。
/// </summary>
public sealed class Cupid : RoleBase, IKiller, IAdditionalWinner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Cupid),
            player => new Cupid(player),
            CustomRoles.Cupid,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            52200,
            SetupOptionItem,
            "cup",
            "#ff6be4",
            true,
            assignInfo: new RoleAssignInfo(CustomRoles.Cupid, CustomRoleTypes.Neutral)
            {
                // 通常のリア充と同時には出さない
                IsInitiallyAssignableCallBack = () => !CustomRoles.Lovers.IsEnable()
            }
        );
    public Cupid(PlayerControl player) : base(RoleInfo, player, () => HasTask.False) { }

    private static OptionItem Cooldown;
    private static OptionItem EnableTimeLimit;
    private static OptionItem TimeLimit;
    private static OptionItem CanSeeLoversRole;
    private enum OptionName { CupidEnabledTimeLimit, CupidTimeLimit, CupidCanSeeCreatedLoversRole }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        EnableTimeLimit = BooleanOptionItem.Create(RoleInfo, 11, OptionName.CupidEnabledTimeLimit, true, false);
        TimeLimit = FloatOptionItem.Create(RoleInfo, 12, OptionName.CupidTimeLimit, new(30f, 600f, 15f), 120f, false)
            .SetValueFormat(OptionFormat.Seconds).SetParent(EnableTimeLimit);
        CanSeeLoversRole = BooleanOptionItem.Create(RoleInfo, 13, OptionName.CupidCanSeeCreatedLoversRole, false, false);
    }

    private byte first = byte.MaxValue;
    private byte second = byte.MaxValue;
    private float elapsed;
    private int shownRemaining = -1;
    private bool Created => second != byte.MaxValue;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(first);
        sender.Writer.Write(second);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        first = reader.ReadByte();
        second = reader.ReadByte();
    }

    public bool IsKiller => false;
    public bool CanUseKillButton() => Player.IsAlive() && !Created && Main.LoversPlayers.Count == 0;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (cupid, target) = info.AttemptTuple;
        info.DoKill = false;
        if (!CanUseKillButton() || target.PlayerId == first) return;

        if (first == byte.MaxValue || Utils.GetPlayerById(first)?.IsAlive() != true)
        {
            first = target.PlayerId;
            SendRPC();
            cupid.SetKillCooldown();
            Utils.NotifyRoles();
            return;
        }
        second = target.PlayerId;
        SendRPC();
        MakeLovers(Utils.GetPlayerById(first), target);
    }
    private static void MakeLovers(PlayerControl a, PlayerControl b)
    {
        Logger.Info($"リア充: {a.GetNameWithRole()} / {b.GetNameWithRole()}", "Cupid");
        Main.LoversPlayers.Clear();
        Main.isLoversDead = false;
        foreach (var lover in new[] { a, b })
        {
            Main.LoversPlayers.Add(lover);
            RoleAssignManager.AddAssigned(CustomRoles.Lovers);
            lover.RpcSetCustomRole(CustomRoles.Lovers);
        }
        RPC.SyncLoversPlayers();
        GameData.Instance.RecomputeTaskCounts();
        foreach (var lover in Main.LoversPlayers)
        {
            var partner = lover.PlayerId == a.PlayerId ? b : a;
            RoleTools.Tell(lover, GetString("Lovers"), string.Format(GetString("CupidLoversMessage"), RoleTools.Name(partner.PlayerId)));
        }
        Utils.NotifyRoles(NoCache: true);
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !EnableTimeLimit.GetBool()) return;
        if (!CanUseKillButton()) return;
        elapsed += Time.fixedDeltaTime;
        var remaining = (int)Math.Ceiling(TimeLimit.GetFloat() - elapsed);
        if (remaining <= 0)
        {
            PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Suicide;
            Player.RpcMurderPlayer(Player);
            return;
        }
        // 名前の下の残り時間は、5秒ごとに送り直す
        var shown = (remaining + 4) / 5 * 5;
        if (shown == shownRemaining) return;
        shownRemaining = shown;
        Utils.NotifyRoles(SpecifySeer: Player);
    }

    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref Color roleColor, ref string roleText)
    {
        if (CanSeeLoversRole.GetBool() && Created && (seen.PlayerId == first || seen.PlayerId == second)) enabled = true;
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (!Is(seer)) return "";
        if (seen.PlayerId == first) return Utils.ColorString(RoleInfo.RoleColor, Created ? "♥" : "♡");
        if (Created && seen.PlayerId == second) return Utils.ColorString(RoleInfo.RoleColor, "♥");
        return "";
    }
    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen) || !EnableTimeLimit.GetBool() || !CanUseKillButton() || shownRemaining < 0) return "";
        return Utils.ColorString(RoleInfo.RoleColor, string.Format(GetString("CupidRemaining"), shownRemaining));
    }

    public bool CheckWin(ref CustomRoles winnerRole)
        => Created && CustomWinnerHolder.WinnerTeam == CustomWinner.Lovers;
}
