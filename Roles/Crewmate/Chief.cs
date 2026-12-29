using AmongUs.GameOptions;
using Hazel;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 村長。キルボタンを押した相手を、一度だけシェリフに任命する。
/// 相手がインポスター(や任命できない第三陣営)だと、村長が自爆する。SuperNewRoles の Chief から。
/// </summary>
public sealed class Chief : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Chief),
            player => new Chief(player),
            CustomRoles.Chief,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Crewmate,
            43200,
            SetupOptionItem,
            "chi",
            "#f8cd46",
            true
        );
    public Chief(PlayerControl player)
    : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem AppointCooldown;
    private static OptionItem CanAppointNeutral;
    private static OptionItem CanAppointNeutralKiller;
    private static OptionItem CanSeeSheriff;
    private static OptionItem SheriffKillCooldown;
    private static OptionItem SheriffShotLimit;
    private enum OptionName
    {
        ChiefAppointCooldown,
        ChiefAppointNeutral,
        ChiefAppointNeutralKiller,
        ChiefCanSeeCreatedSheriff,
        ChiefSheriffKillCooldown,
        ChiefSheriffShotLimit,
    }
    private static void SetupOptionItem()
    {
        AppointCooldown = FloatOptionItem.Create(RoleInfo, 10, OptionName.ChiefAppointCooldown, new(0f, 60f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        CanAppointNeutral = BooleanOptionItem.Create(RoleInfo, 11, OptionName.ChiefAppointNeutral, true, false);
        CanAppointNeutralKiller = BooleanOptionItem.Create(RoleInfo, 12, OptionName.ChiefAppointNeutralKiller, true, false)
            .SetParent(CanAppointNeutral);
        CanSeeSheriff = BooleanOptionItem.Create(RoleInfo, 13, OptionName.ChiefCanSeeCreatedSheriff, false, false);
        SheriffKillCooldown = FloatOptionItem.Create(RoleInfo, 14, OptionName.ChiefSheriffKillCooldown, new(0f, 60f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        SheriffShotLimit = IntegerOptionItem.Create(RoleInfo, 15, OptionName.ChiefSheriffShotLimit, new(1, 10, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private bool used;
    private byte appointedId = byte.MaxValue;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(used);
        sender.Writer.Write(appointedId);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        used = reader.ReadBoolean();
        appointedId = reader.ReadByte();
    }

    // 任命はキルではないので、相手の守りなどは動かさない
    public bool IsKiller => false;
    public bool CanUseKillButton() => Player.IsAlive() && !used;
    public float CalculateKillCooldown() => AppointCooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (chief, target) = info.AttemptTuple;
        info.DoKill = false;
        if (used) return;
        used = true;

        if (!CanAppoint(target))
        {
            SendRPC();
            Logger.Info($"{chief.GetNameWithRole()} の任命失敗: {target.GetNameWithRole()}", "Chief");
            PlayerState.GetByPlayerId(chief.PlayerId).DeathReason = CustomDeathReason.Misfire;
            chief.RpcMurderPlayer(chief);
            return;
        }
        appointedId = target.PlayerId;
        SendRPC();
        Appoint(target);
    }
    private static bool CanAppoint(PlayerControl target)
    {
        if (target.Is(CustomRoleTypes.Impostor)) return false;
        if (!target.Is(CustomRoleTypes.Neutral)) return true;
        if (!CanAppointNeutral.GetBool()) return false;
        return CanAppointNeutralKiller.GetBool() || !target.IsNeutralKiller();
    }
    private void Appoint(PlayerControl target)
    {
        Logger.Info($"{Player.GetNameWithRole()} が {target.GetNameWithRole()} をシェリフに任命", "Chief");
        target.RpcSetCustomRole(CustomRoles.Sheriff);
        var cooldown = SheriffKillCooldown.GetFloat();
        if (target.GetRoleClass() is Sheriff sheriff)
        {
            sheriff.CurrentKillCooldown = cooldown;
            sheriff.ShotLimit = SheriffShotLimit.GetInt();
            sheriff.SyncShotLimit();
        }
        RoleChanger.GiveKillButton(target);
        GameData.Instance.RecomputeTaskCounts();
        Utils.SyncAllSettings();
        _ = new LateTask(() =>
        {
            target.SetKillCooldown(cooldown);
            RoleTools.Tell(target, GetString("Chief"), GetString("ChiefAppointedMessage"));
            Utils.NotifyRoles(NoCache: true);
        }, 0.3f, "ChiefAppoint");
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (!CanSeeSheriff.GetBool() || !Is(seer) || seen.PlayerId != appointedId || !seen.Is(CustomRoles.Sheriff)) return "";
        return Utils.ColorString(RoleInfo.RoleColor, "★");
    }
}
