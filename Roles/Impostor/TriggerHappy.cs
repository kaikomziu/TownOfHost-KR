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

/// <summary>[TOH-KR] トリガーハッピー。能力ボタンで向いている方向へ扇状に撃ち、当たった人を全員倒す。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class TriggerHappy : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(TriggerHappy),
            player => new TriggerHappy(player),
            CustomRoles.TriggerHappy,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            71000,
            SetupOptionItem,
            "trh"
        );
    public TriggerHappy(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Uses;
    private enum OptionName { TriggerHappyUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 40f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.TriggerHappyUses, new(1, 10, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("TriggerHappyButton");
    private Vector2 last, facing = Vector2.right;
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        Vector2 now = player.transform.position;
        // 最後に歩いた向きへ撃つ
        if ((now - last).sqrMagnitude > 0.0004f) facing = (now - last).normalized;
        last = now;
    }
    private IEnumerable<PlayerControl> InCone(float range, float degrees)
    {
        var pos = Player.GetTruePosition();
        return Main.AllAlivePlayerControls
            .Where(p => p.PlayerId != Player.PlayerId && !p.inVent && !p.Is(CustomRoleTypes.Impostor))
            .Where(p => { var d = p.GetTruePosition() - pos; return d.magnitude <= range && Vector2.Angle(facing, d) <= degrees; })
            .OrderBy(p => Vector2.Distance(pos, p.GetTruePosition()));
    }
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        if (remaining <= 0) { ResetCooldown = false; return; }
        remaining--;
        foreach (var target in InCone(4f, 35f).ToArray()) SnrTools.Kill(Player, target, CustomDeathReason.Kill);
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
