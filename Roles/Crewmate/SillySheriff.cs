using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] おばかシェリフ。ときどき陣営を取り違えて、人外を撃つと自爆し、クルーを撃てることがある。
/// 撃てる相手の設定はシェリフと共通。TownOfHost_L(元は TOH-Y)の仕様を参考に作り直した。
/// </summary>
public sealed class SillySheriff : RoleBase, IKiller, ISchrodingerCatOwner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SillySheriff),
            player => new SillySheriff(player),
            CustomRoles.SillySheriff,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Crewmate,
            44500,
            SetupOptionItem,
            "ssh",
            "#e8d28a",
            true
        );
    public SillySheriff(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { shots = ShotLimit.GetInt(); }

    private static OptionItem KillCooldown;
    private static OptionItem ShotLimit;
    private static OptionItem Probability;
    private enum OptionName { SillySheriffShots, SillySheriffProbability }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        ShotLimit = IntegerOptionItem.Create(RoleInfo, 11, OptionName.SillySheriffShots, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
        Probability = IntegerOptionItem.Create(RoleInfo, 12, OptionName.SillySheriffProbability, new(0, 100, 5), 30, false)
            .SetValueFormat(OptionFormat.Percent);
    }

    private int shots;

    public Neutral.SchrodingerCat.TeamType SchrodingerCatChangeTo => Neutral.SchrodingerCat.TeamType.Crew;
    public float CalculateKillCooldown() => CanUseKillButton() ? KillCooldown.GetFloat() : 0f;
    public bool CanUseKillButton() => Player.IsAlive() && shots > 0;
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(shots);
    }
    public override void ReceiveRPC(MessageReader reader) => shots = reader.ReadInt32();

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (killer, target) = info.AttemptTuple;
        if (shots <= 0)
        {
            info.DoKill = false;
            return;
        }
        shots--;
        SendRPC();
        var canKill = Sheriff.CanBeKilledBy(target);
        if (IRandom.Instance.Next(100) < Probability.GetInt()) canKill = !canKill;
        if (!canKill)
        {
            info.DoKill = false;
            PlayerState.GetByPlayerId(killer.PlayerId).DeathReason = CustomDeathReason.Misfire;
            killer.RpcMurderPlayer(killer);
            return;
        }
        killer.ResetKillCooldown();
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(CanUseKillButton() ? Color.yellow : Color.gray, $"({shots})");
}
