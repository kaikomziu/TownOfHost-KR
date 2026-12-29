using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] 自爆魔。能力ボタンで自爆し、近くのインポスターではない人を道連れにする。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class SelfBomber : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SelfBomber),
            player => new SelfBomber(player),
            CustomRoles.SelfBomber,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            65800,
            SetupOptionItem,
            "sbm"
        );
    public SelfBomber(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Radius;
    private enum OptionName { SelfBomberRadius }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Radius = FloatOptionItem.Create(RoleInfo, 11, OptionName.SelfBomberRadius, new(1f, 5f, 0.5f), 2f, false)
            .SetValueFormat(OptionFormat.Multiplier);
    }

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("SelfBomberButton");
    private void KillBy(PlayerControl target, CustomDeathReason reason)
    {
        PlayerState.GetByPlayerId(target.PlayerId).DeathReason = reason;
        target.SetRealKiller(Player);
        target.RpcMurderPlayer(target);
    }
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        Vector2 me = Player.GetTruePosition();
        foreach (var pc in Main.AllAlivePlayerControls.ToArray())
        {
            if (pc.PlayerId == Player.PlayerId || pc.inVent || pc.Is(CustomRoleTypes.Impostor) || Roles.Neutral.Pelican.IsSwallowed(pc.PlayerId)) continue;
            if (Vector2.Distance(me, pc.GetTruePosition()) <= Radius.GetFloat()) KillBy(pc, CustomDeathReason.Bombed);
        }
        KillBy(Player, CustomDeathReason.Suicide);
    }
}
