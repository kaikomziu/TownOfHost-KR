using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] 誘拐犯。変身の相手に選んだ人を、自分の場所へ引き寄せる(見た目は変わらない)。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Kidnapper : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Kidnapper),
            player => new Kidnapper(player),
            CustomRoles.Kidnapper,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            47300,
            SetupOptionItem,
            "kdn"
        );
    public Kidnapper(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 25f, false)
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
        target.RpcSnapToForced(Player.transform.position);
        Player.RpcResetAbilityCooldown();
        return false; // 変身はしない
    }
    public override void AfterMeetingTasks() => readyAt = 0f;
    public override string GetAbilityButtonText() => GetString("KidnapperButton");
}
