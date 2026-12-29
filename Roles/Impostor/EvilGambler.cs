using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] イビルギャンブラー。キルするたびに、次のキルクールが確率で短くも長くもなる。SuperNewRoles の EvilGambler から</summary>
public sealed class EvilGambler : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(EvilGambler),
            player => new EvilGambler(player),
            CustomRoles.EvilGambler,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            43500,
            SetupOptionItem,
            "egb"
        );
    public EvilGambler(PlayerControl player) : base(RoleInfo, player) { }

    private static OptionItem SuccessCooldown;
    private static OptionItem FailureCooldown;
    private static OptionItem SuccessChance;
    private enum OptionName { EvilGamblerSuccessKillCooldown, EvilGamblerFailureKillCooldown, EvilGamblerSuccessChance }
    private static void SetupOptionItem()
    {
        SuccessCooldown = FloatOptionItem.Create(RoleInfo, 10, OptionName.EvilGamblerSuccessKillCooldown, new(2.5f, 60f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
        FailureCooldown = FloatOptionItem.Create(RoleInfo, 11, OptionName.EvilGamblerFailureKillCooldown, new(2.5f, 60f, 2.5f), 45f, false)
            .SetValueFormat(OptionFormat.Seconds);
        SuccessChance = IntegerOptionItem.Create(RoleInfo, 12, OptionName.EvilGamblerSuccessChance, new(10, 90, 10), 50, false)
            .SetValueFormat(OptionFormat.Percent);
    }

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide || !info.CanKill || !info.DoKill) return;
        var success = IRandom.Instance.Next(100) < SuccessChance.GetInt();
        Main.AllPlayerKillCooldown[Player.PlayerId] = (success ? SuccessCooldown : FailureCooldown).GetFloat();
        Player.SyncSettings();
    }
}
