using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] エコー。変身の相手に選んだ人と、自分の場所を入れ替える。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Echo : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Echo),
            player => new Echo(player),
            CustomRoles.Echo,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            62800,
            SetupOptionItem,
            "ech18"
        );
    public Echo(PlayerControl player) : base(RoleInfo, player)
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
        if (!RoleTools.CanMove(Player)) return false;
        Vector2 mine = Player.transform.position;
        Vector2 theirs = target.transform.position;
        Player.RpcSnapToForced(theirs);
        target.RpcSnapToForced(mine);
        Player.RpcResetAbilityCooldown();
        return false; // 見た目は変えない
    }
    public override void AfterMeetingTasks() => readyAt = 0f;
}
