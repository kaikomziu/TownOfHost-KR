using AmongUs.GameOptions;

using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// イビルサイエンティスト(SuperNewRoles より)(Town Of Host-P-P から移植)
/// 好きなタイミングで一定時間透明になれるインポスター。
/// Among Us 本来のファントムの「消える」をそのまま使う(能力ボタンの横取りはしない)。
/// </summary>
public sealed class EvilScientist : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(EvilScientist),
            player => new EvilScientist(player),
            CustomRoles.EvilScientist,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            11300,
            SetupOptionItem,
            "esc"
        );
    public EvilScientist(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        KillCooldown = OptionKillCooldown.GetFloat();
        Cooldown = OptionCooldown.GetFloat();
        Duration = OptionDuration.GetFloat();
    }
    private static OptionItem OptionKillCooldown;
    private static OptionItem OptionCooldown;
    private static OptionItem OptionDuration;
    private static float KillCooldown;
    private static float Cooldown;
    private static float Duration;

    enum OptionName
    {
        EvilScientistDuration
    }
    private static void SetupOptionItem()
    {
        OptionKillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(0f, 180f, 0.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionCooldown = FloatOptionItem.Create(RoleInfo, 11, GeneralOption.Cooldown, new(0f, 180f, 0.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionDuration = FloatOptionItem.Create(RoleInfo, 12, OptionName.EvilScientistDuration, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    public float CalculateKillCooldown() => KillCooldown;
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = Cooldown;
        AURoleOptions.PhantomDuration = Duration;
    }
}
