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

/// <summary>[TOH-KR] クノイチ。能力ボタンで向いている方向にクナイを投げ、同じ人に何回か当てると倒せる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Kunoichi : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Kunoichi),
            player => new Kunoichi(player),
            CustomRoles.Kunoichi,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            70900,
            SetupOptionItem,
            "kni"
        );
    public Kunoichi(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Hits;
    private enum OptionName { KunoichiHits }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Hits = IntegerOptionItem.Create(RoleInfo, 11, OptionName.KunoichiHits, new(1, 10, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private readonly Dictionary<byte, int> hits = new();

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("KunoichiButton");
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
        var target = InCone(5f, 25f).FirstOrDefault();
        if (target == null) return;
        hits.TryGetValue(target.PlayerId, out var n);
        hits[target.PlayerId] = ++n;
        if (n >= Hits.GetInt()) SnrTools.Kill(Player, target, CustomDeathReason.Kill);
        else Player.KillFlash();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && hits.TryGetValue(seen.PlayerId, out var n) ? Utils.ColorString(Palette.ImpostorRed, $"†{n}") : "";
    }
}
