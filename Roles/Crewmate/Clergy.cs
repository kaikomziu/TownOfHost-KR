using AmongUs.GameOptions;
using UnityEngine;
using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 聖職者。ベントのボタンを押すと、しばらくインポスターの視界が狭くなる。SuperNewRoles の Clergy から。
/// </summary>
public sealed class Clergy : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Clergy),
            player => new Clergy(player),
            CustomRoles.Clergy,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            43700,
            SetupOptionItem,
            "cle",
            "#fff4c4"
        );
    public Clergy(PlayerControl player) : base(RoleInfo, player) { }

    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private static OptionItem VisionMultiplier;
    private static OptionItem AffectNeutralKiller;
    private enum OptionName { ClergyDuration, ClergyVisionMultiplier, ClergyAffectNeutralKiller }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(5f, 120f, 5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.ClergyDuration, new(5f, 60f, 5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
        VisionMultiplier = FloatOptionItem.Create(RoleInfo, 12, OptionName.ClergyVisionMultiplier, new(0.1f, 0.9f, 0.1f), 0.3f, false)
            .SetValueFormat(OptionFormat.Multiplier);
        AffectNeutralKiller = BooleanOptionItem.Create(RoleInfo, 13, OptionName.ClergyAffectNeutralKiller, false, false);
    }

    private static bool active;
    private static int generation; // 会議をまたいだ解除予約を無効にする
    private float lastUse = float.MinValue;

    [GameModuleInitializer]
    public static void Init()
    {
        active = false;
        generation++;
    }

    /// <summary>効果中なら、対象の視界を狭くする</summary>
    public static void ApplyVision(PlayerControl player, IGameOptions opt)
    {
        if (!active || !(player.Is(CustomRoleTypes.Impostor) || (AffectNeutralKiller.GetBool() && player.IsNeutralKiller()))) return;
        var rate = VisionMultiplier.GetFloat();
        opt.SetFloat(FloatOptionNames.ImpostorLightMod, opt.GetFloat(FloatOptionNames.ImpostorLightMod) * rate);
        opt.SetFloat(FloatOptionNames.CrewLightMod, opt.GetFloat(FloatOptionNames.CrewLightMod) * rate);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (active || Time.time - lastUse < Cooldown.GetFloat()) return false;
        lastUse = Time.time;
        active = true;
        var current = ++generation;
        Utils.SyncAllSettings();
        _ = new LateTask(() =>
        {
            if (current != generation) return;
            active = false;
            Utils.SyncAllSettings();
        }, Duration.GetFloat(), "Clergy");
        return false;
    }
    public override void OnStartMeeting()
    {
        active = false;
        generation++;
    }
    public override string GetAbilityButtonText() => GetString("ClergyButton");
}
