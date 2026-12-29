using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] フリーザー。変身の相手に選んだ人を、少しの間動けなくする。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Freezer : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Freezer),
            player => new Freezer(player),
            CustomRoles.Freezer,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            62900,
            SetupOptionItem,
            "fre19"
        );
    public Freezer(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private enum OptionName { FreezerDuration }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.FreezerDuration, new(2f, 30f, 1f), 8f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    private float readyAt;

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.ShapeshifterCooldown = Cooldown.GetFloat();

    public override bool OnCheckShapeshift(PlayerControl target, ref bool animate)
    {
        animate = false;
        if (!AmongUsClient.Instance.AmHost || target.PlayerId == Player.PlayerId || Time.time < readyAt) return false;
        if (GameStates.IsMeeting || !Player.IsAlive() || !RoleTools.CanMove(target) || Roles.Neutral.Pelican.IsSwallowed(target.PlayerId)) return false;
        readyAt = Time.time + Cooldown.GetFloat();
        if (Main.AllPlayerSpeed[target.PlayerId] <= Main.MinSpeed) return false;
        var speed = Main.AllPlayerSpeed[target.PlayerId];
        Main.AllPlayerSpeed[target.PlayerId] = Main.MinSpeed;
        target.MarkDirtySettings();
        _ = new LateTask(() =>
        {
            Main.AllPlayerSpeed[target.PlayerId] = speed;
            target.MarkDirtySettings();
        }, Duration.GetFloat(), "Freezer");
        Player.RpcResetAbilityCooldown();
        return false; // 見た目は変えない
    }
    public override void AfterMeetingTasks() => readyAt = 0f;
}
