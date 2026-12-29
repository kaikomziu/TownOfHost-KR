using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] 妖狐。キルされにくく、ゲーム終了まで生き残ると勝利を横取りする。
/// TownOfHost_L(Town Of Host-K から)の Fox を参考に、簡単な形にしたもの。
/// </summary>
public sealed class Fox : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Fox),
            player => new Fox(player),
            CustomRoles.Fox,
            () => OptionCanVent.GetBool() ? RoleTypes.Engineer : RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            52600,
            SetupOptionItem,
            "fox",
            "#d288ee",
            countType: CountTypes.None,
            assignInfo: new RoleAssignInfo(CustomRoles.Fox, CustomRoleTypes.Neutral)
            {
                AssignCountRule = new(1, 1, 1)
            }
        );
    public Fox(PlayerControl player) : base(RoleInfo, player, () => HasTask.False) => guard = GuardCount.GetInt();

    private static OptionItem GuardCount;
    private static OptionItem OptionCanVent;
    private enum OptionName { FoxGuardCount }
    private static void SetupOptionItem()
    {
        GuardCount = IntegerOptionItem.Create(RoleInfo, 10, OptionName.FoxGuardCount, new(0, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
        OptionCanVent = BooleanOptionItem.Create(RoleInfo, 11, GeneralOption.CanVent, true, false);
    }

    private int guard;

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = 15f;
        AURoleOptions.EngineerInVentMaxTime = 5f;
    }
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(guard);
    }
    public override void ReceiveRPC(MessageReader reader) => guard = reader.ReadInt32();

    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        // クルー(シェリフなど)からのキルは防げない
        if (info.IsSuicide || guard <= 0 || info.AttemptKiller.Is(CustomRoleTypes.Crewmate)) return true;
        guard--;
        SendRPC();
        Logger.Info($"{Player.GetNameWithRole()} がキルを防いだ(残り{guard})", "Fox");
        info.AttemptKiller.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    /// <summary>勝利を横取りできる状態か</summary>
    public bool CanSteal() => Player.IsAlive();

    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(guard > 0 ? RoleInfo.RoleColor : Color.gray, $"({guard})");
}
