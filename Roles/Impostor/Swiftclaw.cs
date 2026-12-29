using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] スイフトクロー。能力ボタンで、短い時間だけ一気に速く走る。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Swiftclaw : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Swiftclaw),
            player => new Swiftclaw(player),
            CustomRoles.Swiftclaw,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            47100,
            SetupOptionItem,
            "swc"
        );
    public Swiftclaw(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Multiplier;
    private static OptionItem Duration;
    private enum OptionName { SwiftclawMultiplier, SwiftclawDuration }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Multiplier = FloatOptionItem.Create(RoleInfo, 11, OptionName.SwiftclawMultiplier, new(1.5f, 5f, 0.5f), 3f, false)
            .SetValueFormat(OptionFormat.Multiplier);
        Duration = FloatOptionItem.Create(RoleInfo, 12, OptionName.SwiftclawDuration, new(0.5f, 5f, 0.5f), 1.5f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();

    private bool active;
    private float normalSpeed;
    private int generation;

    private void Boost(float multiplier, float seconds)
    {
        if (active) return;
        active = true;
        normalSpeed = Main.AllPlayerSpeed[Player.PlayerId];
        Main.AllPlayerSpeed[Player.PlayerId] = normalSpeed * multiplier;
        Player.MarkDirtySettings();
        var current = ++generation;
        _ = new LateTask(() => { if (current == generation) Stop(); }, seconds, "SpeedBoost");
    }
    private void Stop()
    {
        if (!active) return;
        active = false;
        generation++;
        Main.AllPlayerSpeed[Player.PlayerId] = normalSpeed;
        Player.MarkDirtySettings();
    }
    public override void OnStartMeeting() => Stop();
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || active || GameStates.IsMeeting || !Player.IsAlive()) return;
        ResetCooldown = true;
        Boost(Multiplier.GetFloat(), Duration.GetFloat());
    }
    public override string GetAbilityButtonText() => GetString("SwiftclawButton");
}
