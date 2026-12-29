using AmongUs.GameOptions;

using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] 波動砲。ファントムのボタンで撃つ。SuperNewRoles の WaveCannon から移植</summary>
public sealed class WaveCannon : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(WaveCannon),
            player => new WaveCannon(player),
            CustomRoles.WaveCannon,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            42900,
            SetupOptionItem,
            "wc",
            "#ff1919"
        );
    public WaveCannon(PlayerControl player)
    : base(RoleInfo, player)
        => beam = new(player, target => OptionFriendlyFire.GetBool() || !target.Is(CustomRoleTypes.Impostor));

    private readonly WaveCannonBeam beam;
    private static OptionItem OptionKillCooldown;
    private static OptionItem OptionCooldown;
    private static OptionItem OptionChargeTime;
    private static OptionItem OptionFriendlyFire;
    enum OptionName { WaveCannonChargeTime, WaveCannonFriendlyFire }

    private static void SetupOptionItem()
    {
        OptionKillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionCooldown = FloatOptionItem.Create(RoleInfo, 11, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionChargeTime = FloatOptionItem.Create(RoleInfo, 12, OptionName.WaveCannonChargeTime, new(0.5f, 15f, 0.5f), 3f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionFriendlyFire = BooleanOptionItem.Create(RoleInfo, 13, OptionName.WaveCannonFriendlyFire, true, false);
    }

    public float CalculateKillCooldown() => OptionKillCooldown.GetFloat();
    public override bool OnEnterVent(PlayerPhysics physics, int ventId) => !beam.Busy;
    public override void ApplyGameOptions(IGameOptions opt)
    {
        // ボタンを押してから撃ち終わるまでの分を足す
        AURoleOptions.PhantomCooldown = OptionCooldown.GetFloat() + OptionChargeTime.GetFloat() + WaveCannonBeam.BeamDuration;
    }
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost) return;
        ResetCooldown = beam.TryStart(OptionChargeTime.GetFloat());
    }
    // チャージ中・発射中はキルしない
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (beam.Busy) info.DoKill = false;
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (AmongUsClient.Instance.AmHost) beam.Tick();
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target) => beam.Cancel();
    public override void OnStartMeeting() => beam.Cancel();
    public override string GetAbilityButtonText() => GetString("WaveCannonButton");
}
