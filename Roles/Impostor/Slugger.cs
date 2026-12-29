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

/// <summary>[TOH-KR] スラッガー。能力ボタンで構え、少し後に周りの人をまとめて倒す。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Slugger : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Slugger),
            player => new Slugger(player),
            CustomRoles.Slugger,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            65900,
            SetupOptionItem,
            "slg"
        );
    public Slugger(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Radius;
    private static OptionItem Charge;
    private enum OptionName { SluggerRadius, SluggerCharge }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 35f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Radius = FloatOptionItem.Create(RoleInfo, 11, OptionName.SluggerRadius, new(1f, 4f, 0.5f), 1.5f, false)
            .SetValueFormat(OptionFormat.Multiplier);
        Charge = FloatOptionItem.Create(RoleInfo, 12, OptionName.SluggerCharge, new(0.5f, 10f, 0.5f), 2f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("SluggerButton");
    private void KillBy(PlayerControl target, CustomDeathReason reason)
    {
        PlayerState.GetByPlayerId(target.PlayerId).DeathReason = reason;
        target.SetRealKiller(Player);
        target.RpcMurderPlayer(target);
    }
    private int swing;
    public override void OnStartMeeting() => swing++;
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        var current = ++swing;
        _ = new LateTask(() =>
        {
            if (current != swing || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
            Vector2 me = Player.GetTruePosition();
            foreach (var pc in Main.AllAlivePlayerControls.ToArray())
            {
                if (pc.PlayerId == Player.PlayerId || pc.inVent || pc.Is(CustomRoleTypes.Impostor) || Roles.Neutral.Pelican.IsSwallowed(pc.PlayerId)) continue;
                if (Vector2.Distance(me, pc.GetTruePosition()) <= Radius.GetFloat()) KillBy(pc, CustomDeathReason.Kill);
            }
        }, Charge.GetFloat(), "Slugger");
    }
}
