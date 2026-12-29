using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] メディック。キルボタンで 1 人にシールドを付ける。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Medic : RoleBase, IKiller, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Medic),
            player => new Medic(player),
            CustomRoles.Medic,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Crewmate,
            46000,
            SetupOptionItem,
            "mdc",
            "#4fd1c5",
            true
        );
    public Medic(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static OptionItem RemoveOnDeath;
    private enum OptionName { MedicRemoveOnDeath }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 60f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
        RemoveOnDeath = BooleanOptionItem.Create(RoleInfo, 11, OptionName.MedicRemoveOnDeath, true, false);
    }

    private byte shieldedId = byte.MaxValue;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(shieldedId);
    }
    public override void ReceiveRPC(MessageReader reader) => shieldedId = reader.ReadByte();

    // 守るだけでキルはしない
    public bool IsKiller => false;
    public bool CanUseKillButton() => Player.IsAlive() && shieldedId == byte.MaxValue;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (killer, target) = info.AttemptTuple;
        info.DoKill = false;
        if (shieldedId != byte.MaxValue) return;
        shieldedId = target.PlayerId;
        SendRPC();
        Logger.Info($"{killer.GetNameWithRole()} が {target.GetNameWithRole()} にシールドを付けた", "Medic");
        killer.RpcProtectedMurderPlayer(target);
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    /// <summary>シールドがキルを防ぐなら true(ホストだけ)</summary>
    public static bool IsShielded(PlayerControl target)
    {
        foreach (var pc in Main.AllPlayerControls)
            if (pc.GetRoleClass() is Medic medic && medic.shieldedId == target.PlayerId
                && (pc.IsAlive() || !RemoveOnDeath.GetBool()))
                return true;
        return false;
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == shieldedId ? Utils.ColorString(RoleInfo.RoleColor, "✚") : "";
    }
}
