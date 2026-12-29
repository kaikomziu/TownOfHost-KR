using AmongUs.GameOptions;

using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] ジャッカル波動砲。波動砲を撃てるジャッカル。SuperNewRoles の WaveCannonJackal から移植(サイドキックは無し)</summary>
public sealed class JackalWaveCannon : RoleBase, IKiller, IUsePhantomButton, ISchrodingerCatOwner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(JackalWaveCannon),
            player => new JackalWaveCannon(player),
            CustomRoles.JackalWaveCannon,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Neutral,
            51400,
            SetupOptionItem,
            "jwc",
            "#00b4eb",
            true,
            countType: CountTypes.Jackal,
            assignInfo: new RoleAssignInfo(CustomRoles.JackalWaveCannon, CustomRoleTypes.Neutral)
            {
                AssignCountRule = new(1, 1, 1)
            }
        );
    public JackalWaveCannon(PlayerControl player)
    : base(RoleInfo, player, () => HasTask.False)
        => beam = new(player, target => OptionFriendlyFire.GetBool() || !IsJackalTeam(target));

    public static bool IsJackalTeam(PlayerControl player)
        => player.GetCustomRole() is CustomRoles.Jackal or CustomRoles.JackalWaveCannon or CustomRoles.JackalStar;

    private readonly WaveCannonBeam beam;
    private static OptionItem OptionKillCooldown;
    private static OptionItem OptionCooldown;
    private static OptionItem OptionChargeTime;
    private static OptionItem OptionFriendlyFire;
    private static OptionItem OptionCanVent;
    private static OptionItem OptionCanSabotage;
    private static OptionItem OptionImpostorVision;
    enum OptionName { WaveCannonChargeTime, WaveCannonFriendlyFire }

    public SchrodingerCat.TeamType SchrodingerCatChangeTo => SchrodingerCat.TeamType.Jackal;

    private static OptionItem OptionCanSidekick; // [TOH-KR]
    private enum SidekickOptionName { JackalCanSidekick }
    private static void SetupOptionItem()
    {
        OptionKillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionCooldown = FloatOptionItem.Create(RoleInfo, 11, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionChargeTime = FloatOptionItem.Create(RoleInfo, 12, OptionName.WaveCannonChargeTime, new(0.5f, 15f, 0.5f), 3f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionFriendlyFire = BooleanOptionItem.Create(RoleInfo, 13, OptionName.WaveCannonFriendlyFire, false, false);
        OptionCanVent = BooleanOptionItem.Create(RoleInfo, 14, GeneralOption.CanVent, true, false);
        OptionCanSabotage = BooleanOptionItem.Create(RoleInfo, 15, GeneralOption.CanUseSabotage, false, false);
        OptionImpostorVision = BooleanOptionItem.Create(RoleInfo, 16, GeneralOption.ImpostorVision, true, false);
        OptionCanSidekick = BooleanOptionItem.Create(RoleInfo, 17, SidekickOptionName.JackalCanSidekick, false, false);
    }

    public float CalculateKillCooldown() => OptionKillCooldown.GetFloat();
    public bool CanUseSabotageButton() => OptionCanSabotage.GetBool();
    public bool CanUseImpostorVentButton() => OptionCanVent.GetBool();
    public void ApplySchrodingerCatOptions(IGameOptions option) => option.SetVision(OptionImpostorVision.GetBool());
    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref UnityEngine.Color roleColor, ref string roleText)
    {
        if (IsJackalTeam(seen)) enabled = true;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId) => !beam.Busy && OptionCanVent.GetBool();
    public override void ApplyGameOptions(IGameOptions opt)
    {
        opt.SetVision(OptionImpostorVision.GetBool());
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
    private bool madeServant; // [TOH-KR]
    public override void Add()
    {
        if (OptionCanSidekick.GetBool()) Patches.PetActionManager.Register(Player.PlayerId, MakeServant);
    }
    public override void OnDestroy() => Patches.PetActionManager.Unregister(Player.PlayerId);
    private void MakeServant()
    {
        if (!AmongUsClient.Instance.AmHost || madeServant || GameStates.IsMeeting || !Player.IsAlive()) return;
        var target = Modules.SnrTools.Nearest(Player, 1.8f, p => !p.Is(CustomRoles.Jackal) && Modules.SnrTools.CanConvert(p));
        if (target == null) return;
        madeServant = true;
        Modules.SnrTools.Convert(target, CustomRoles.SidekickWaveCannon);
    }
}
