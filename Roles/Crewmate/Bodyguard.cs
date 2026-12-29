using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] ボディガード。近くで誰かがキルされそうになると、身代わりになって防ぐ。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Bodyguard : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Bodyguard),
            player => new Bodyguard(player),
            CustomRoles.Bodyguard,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            45900,
            SetupOptionItem,
            "bdg",
            "#5d8aa8"
        );
    public Bodyguard(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Radius;
    private enum OptionName { BodyguardRadius }
    private static void SetupOptionItem()
    {
        Radius = FloatOptionItem.Create(RoleInfo, 10, OptionName.BodyguardRadius, new(0.5f, 5f, 0.5f), 1.5f, false)
            .SetValueFormat(OptionFormat.Multiplier);
    }

    /// <summary>身代わりになる人がいれば、代わりに倒して true(ホストだけ)</summary>
    public static bool TrySacrifice(MurderInfo info)
    {
        if (info.IsSuicide) return false;
        var (killer, target) = info.AttemptTuple;
        var center = target.GetTruePosition();
        foreach (var pc in Main.AllAlivePlayerControls)
        {
            if (pc.GetRoleClass() is not Bodyguard) continue;
            if (pc.PlayerId == killer.PlayerId || pc.PlayerId == target.PlayerId || pc.inVent) continue;
            if (Vector2.Distance(center, pc.GetTruePosition()) > Radius.GetFloat()) continue;
            Logger.Info($"{pc.GetNameWithRole()} が {target.GetNameWithRole()} の身代わりになった", "Bodyguard");
            PlayerState.GetByPlayerId(pc.PlayerId).DeathReason = CustomDeathReason.Kill;
            pc.SetRealKiller(killer);
            killer.RpcMurderPlayer(pc);
            return true;
        }
        return false;
    }
}
