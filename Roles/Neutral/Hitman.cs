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
/// [TOH-KR] 殺し屋。指定された相手を決まった数キルすると、その場で単独勝利。
/// 時間切れか、相手以外のキルで失敗が増える。SuperNewRoles の Hitman から。
/// </summary>
public sealed class Hitman : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Hitman),
            player => new Hitman(player),
            CustomRoles.Hitman,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            52300,
            SetupOptionItem,
            "hit",
            "#3ba0a0",
            true
        );
    public Hitman(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    {
        timer = ChangeTime.GetFloat();
    }

    private static OptionItem KillCooldown;
    private static OptionItem ChangeTime;
    private static OptionItem WinCount;
    private static OptionItem SuicideOnFail;
    private static OptionItem FailLimit;
    private static OptionItem OptionCanVent;
    private static OptionItem OptionImpostorVision;
    private enum OptionName { HitmanChangeTargetTime, HitmanWinKillCount, HitmanSuicideOnFail, HitmanFailLimit }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 60f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        ChangeTime = FloatOptionItem.Create(RoleInfo, 11, OptionName.HitmanChangeTargetTime, new(20f, 180f, 5f), 60f, false)
            .SetValueFormat(OptionFormat.Seconds);
        WinCount = IntegerOptionItem.Create(RoleInfo, 12, OptionName.HitmanWinKillCount, new(1, 10, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
        SuicideOnFail = BooleanOptionItem.Create(RoleInfo, 13, OptionName.HitmanSuicideOnFail, false, false);
        FailLimit = IntegerOptionItem.Create(RoleInfo, 14, OptionName.HitmanFailLimit, new(1, 10, 1), 3, false)
            .SetValueFormat(OptionFormat.Times).SetParent(SuicideOnFail);
        OptionCanVent = BooleanOptionItem.Create(RoleInfo, 15, GeneralOption.CanVent, false, false);
        OptionImpostorVision = BooleanOptionItem.Create(RoleInfo, 16, GeneralOption.ImpostorVision, false, false);
    }

    private byte targetId = byte.MaxValue;
    private int success;
    private int failed;
    private float timer;
    private string shown = "";

    public float CalculateKillCooldown() => KillCooldown.GetFloat();
    public bool CanUseSabotageButton() => false;
    public bool CanUseImpostorVentButton() => OptionCanVent.GetBool();
    public override bool OnEnterVent(PlayerPhysics physics, int ventId) => OptionCanVent.GetBool();
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(OptionImpostorVision.GetBool());

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(targetId);
        sender.Writer.Write(success);
        sender.Writer.Write(failed);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        targetId = reader.ReadByte();
        success = reader.ReadInt32();
        failed = reader.ReadInt32();
    }

    private void Select()
    {
        var candidates = Main.AllAlivePlayerControls
            .Where(p => p.PlayerId != Player.PlayerId && p.PlayerId != targetId && !p.Is(CustomRoles.GM)).ToArray();
        targetId = candidates.Length == 0 ? byte.MaxValue : candidates[IRandom.Instance.Next(candidates.Length)].PlayerId;
        timer = ChangeTime.GetFloat();
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    /// <summary>失敗を数える。自殺したら true</summary>
    private bool Fail()
    {
        failed++;
        SendRPC();
        if (!SuicideOnFail.GetBool() || failed < FailLimit.GetInt()) return false;
        PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Suicide;
        Player.RpcMurderPlayer(Player);
        return true;
    }

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        if (info.AttemptTarget.PlayerId != targetId)
        {
            _ = new LateTask(() => { if (Player.IsAlive()) Fail(); }, 0.5f, "HitmanFail");
            return;
        }
        success++;
        Logger.Info($"{Player.GetNameWithRole()} が目標をキル({success}/{WinCount.GetInt()})", "Hitman");
        if (success >= WinCount.GetInt())
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Hitman);
            CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
            return;
        }
        Select();
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive() || StartReveal.Active) return;
        var target = Utils.GetPlayerById(targetId);
        if (target == null || !target.IsAlive())
        {
            Select();
            return;
        }
        timer -= Time.fixedDeltaTime;
        if (timer <= 0f)
        {
            if (!Fail()) Select();
            return;
        }
        // 矢印と残り時間(5秒ごと)は、変わった時だけ送り直す
        var next = $"{RoleTools.Arrow(Player.transform.position, target.transform.position)} {((int)timer + 4) / 5 * 5}";
        if (next == shown) return;
        shown = next;
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen) || !Player.IsAlive() || targetId == byte.MaxValue) return "";
        return Utils.ColorString(RoleInfo.RoleColor, string.Format(GetString("HitmanTarget"), RoleTools.Name(targetId), shown));
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(RoleInfo.RoleColor, SuicideOnFail.GetBool()
            ? $"({success}/{WinCount.GetInt()} ×{failed}/{FailLimit.GetInt()})"
            : $"({success}/{WinCount.GetInt()})");
}
