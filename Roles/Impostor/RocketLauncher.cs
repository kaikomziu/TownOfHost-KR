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
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] ロケットランチャー。能力ボタンで近くの人を捕まえ、もう一度押すと向いている方向へ撃ち出す。壁か人に当たると爆発する。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class RocketLauncher : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(RocketLauncher),
            player => new RocketLauncher(player),
            CustomRoles.RocketLauncher,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            72300,
            SetupOptionItem,
            "rkl"
        );
    public RocketLauncher(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Radius;
    private enum OptionName { RocketLauncherRadius }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Radius = FloatOptionItem.Create(RoleInfo, 11, OptionName.RocketLauncherRadius, new(0.5f, 5f, 0.5f), 1.5f, false)
            .SetValueFormat(OptionFormat.Multiplier);
    }

    private byte ammoId = byte.MaxValue;
    private bool flying;
    private Vector2 pos, direction, last, facing = Vector2.right;
    private float time, step;

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("RocketLauncherButton");
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        if (flying) { ResetCooldown = false; return; }
        if (ammoId == byte.MaxValue)
        {
            var near = SnrTools.Nearest(Player, 1.8f, p => !p.Is(CustomRoleTypes.Impostor));
            if (near == null) { ResetCooldown = false; return; }
            ammoId = near.PlayerId;
            ResetCooldown = false;
        }
        else
        {
            flying = true;
            pos = Player.GetTruePosition();
            direction = facing;
            time = 0f;
        }
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void OnStartMeeting() { ammoId = byte.MaxValue; flying = false; }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting) return;
        Vector2 now = player.transform.position;
        if ((now - last).sqrMagnitude > 0.0004f) facing = (now - last).normalized;
        last = now;
        if (ammoId == byte.MaxValue) return;
        var target = Utils.GetPlayerById(ammoId);
        if (target == null || !target.IsAlive() || !player.IsAlive()) { ammoId = byte.MaxValue; flying = false; return; }
        step -= Time.fixedDeltaTime;
        if (step > 0f) return;
        step = 0.1f;
        if (!flying)
        {
            if (RoleTools.CanMove(target)) target.RpcSnapToForced(now, SendOption.None);
            return;
        }
        var next = pos + direction * 0.8f;
        time += 0.1f;
        var hitWall = PhysicsHelpers.AnythingBetween(pos, next, Constants.ShipOnlyMask, false);
        var hitPlayer = Main.AllAlivePlayerControls.Any(p => p.PlayerId != ammoId && p.PlayerId != player.PlayerId && Vector2.Distance(p.GetTruePosition(), next) < 0.6f);
        if (!hitWall) pos = next;
        target.RpcSnapToForced(pos, SendOption.None);
        if (hitWall || hitPlayer || time > 2f) Explode();
    }
    private void Explode()
    {
        flying = false;
        var center = pos;
        var shot = ammoId;
        ammoId = byte.MaxValue;
        foreach (var target in Main.AllAlivePlayerControls.Where(p => p.PlayerId != Player.PlayerId && !p.inVent
            && (p.PlayerId == shot || Vector2.Distance(p.GetTruePosition(), center) <= Radius.GetFloat())).ToArray())
            SnrTools.Kill(Player, target, CustomDeathReason.Bombed);
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == ammoId ? Utils.ColorString(Palette.ImpostorRed, "◎") : "";
    }
}
