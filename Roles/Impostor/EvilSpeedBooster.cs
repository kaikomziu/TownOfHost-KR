using AmongUs.GameOptions;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] イビルスピードブースター。ファントムのボタンで、しばらく速く動ける。SuperNewRoles の EvilSpeedBooster から。
/// </summary>
public sealed class EvilSpeedBooster : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(EvilSpeedBooster),
            player => new EvilSpeedBooster(player),
            CustomRoles.EvilSpeedBooster,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            44100,
            SetupOptionItem,
            "esb"
        );
    public EvilSpeedBooster(PlayerControl player) : base(RoleInfo, player) { }

    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private static OptionItem Multiplier;
    private enum OptionName { EvilSpeedBoosterDuration, EvilSpeedBoosterMultiplier }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.EvilSpeedBoosterDuration, new(2.5f, 30f, 2.5f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Multiplier = FloatOptionItem.Create(RoleInfo, 12, OptionName.EvilSpeedBoosterMultiplier, new(1.25f, 3f, 0.25f), 2f, false)
            .SetValueFormat(OptionFormat.Multiplier);
    }

    private bool boosting;
    private float normalSpeed;
    private int generation;

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || boosting || GameStates.IsMeeting || !Player.IsAlive()) return;
        ResetCooldown = true;
        boosting = true;
        normalSpeed = Main.AllPlayerSpeed[Player.PlayerId];
        Main.AllPlayerSpeed[Player.PlayerId] = normalSpeed * Multiplier.GetFloat();
        Player.MarkDirtySettings();
        var current = ++generation;
        _ = new LateTask(() => { if (current == generation) Stop(); }, Duration.GetFloat(), "EvilSpeedBooster");
    }
    private void Stop()
    {
        if (!boosting) return;
        boosting = false;
        generation++;
        Main.AllPlayerSpeed[Player.PlayerId] = normalSpeed;
        Player.MarkDirtySettings();
    }
    public override void OnStartMeeting() => Stop();
    public override string GetAbilityButtonText() => GetString("EvilSpeedBoosterButton");
}
