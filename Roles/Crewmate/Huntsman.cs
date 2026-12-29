using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] 狩人。キルボタンで 1 人を次の会議まで護衛する。続けて同じ人は守れない。</summary>
public sealed class Huntsman : RoleBase, IKiller, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Huntsman),
            player => new Huntsman(player),
            CustomRoles.Huntsman,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Crewmate,
            64300,
            SetupOptionItem,
            "hts",
            "#8fbc5a",
            true
        );
    public Huntsman(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
        => Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);

    private byte guardedId = byte.MaxValue;
    private byte previousId = byte.MaxValue;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(guardedId);
        sender.Writer.Write(previousId);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        guardedId = reader.ReadByte();
        previousId = reader.ReadByte();
    }

    public bool IsKiller => false;
    public bool CanUseKillButton() => Player.IsAlive() && guardedId == byte.MaxValue;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (killer, target) = info.AttemptTuple;
        info.DoKill = false;
        if (guardedId != byte.MaxValue || target.PlayerId == previousId) return;
        guardedId = target.PlayerId;
        SendRPC();
        Logger.Info($"{killer.GetNameWithRole()} が {target.GetNameWithRole()} を護衛", "Huntsman");
        killer.RpcProtectedMurderPlayer(target);
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    /// <summary>護衛がキルを防ぐなら true(ホストだけ)。狩人が生きている間だけ効く</summary>
    public static bool IsGuarded(PlayerControl target)
    {
        foreach (var pc in Main.AllAlivePlayerControls)
            if (pc.GetRoleClass() is Huntsman huntsman && huntsman.guardedId == target.PlayerId) return true;
        return false;
    }
    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        previousId = guardedId;
        guardedId = byte.MaxValue;
        SendRPC();
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == guardedId ? Utils.ColorString(RoleInfo.RoleColor, "◈") : "";
    }
}
