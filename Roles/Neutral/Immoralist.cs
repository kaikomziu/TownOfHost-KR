using System.Linq;
using AmongUs.GameOptions;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] 背徳者。妖狐が誰かわかり、妖狐が勝てば一緒に勝つ。妖狐がいなくなると後を追う。
/// Nebula on the Ship の Immoralist を参考にしたもの。
/// </summary>
public sealed class Immoralist : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Immoralist),
            player => new Immoralist(player),
            CustomRoles.Immoralist,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            52700,
            null,
            "imm",
            "#a864c4",
            assignInfo: new RoleAssignInfo(CustomRoles.Immoralist, CustomRoleTypes.Neutral)
            {
                // 妖狐がいる設定の時だけ出る
                IsInitiallyAssignableCallBack = () => CustomRoles.Fox.IsEnable()
            }
        );
    public Immoralist(PlayerControl player) : base(RoleInfo, player, () => HasTask.False) { }

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive() || StartReveal.Active) return;
        var foxes = Main.AllPlayerControls.Where(p => p.Is(CustomRoles.Fox)).ToArray();
        if (foxes.Length == 0 || foxes.Any(p => p.IsAlive())) return;
        PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.FollowingSuicide;
        Player.RpcMurderPlayer(Player);
    }
    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref Color roleColor, ref string roleText)
    {
        if (seen.Is(CustomRoles.Fox)) enabled = true;
    }
}
