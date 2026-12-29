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

/// <summary>[TOH-KR] 突き落とし師。能力ボタンで近くの人を突き落とす。はしごの近くなら死体ははしごの下、それ以外では死体が残らない。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Pusher : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Pusher),
            player => new Pusher(player),
            CustomRoles.Pusher,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            70700,
            SetupOptionItem,
            "psh"
        );
    public Pusher(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 40f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("PusherButton");
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        var target = SnrTools.Nearest(Player, 1.5f, p => !p.Is(CustomRoleTypes.Impostor));
        if (target == null) { ResetCooldown = false; return; }
        var pos = target.GetTruePosition();
        var ladder = Object.FindObjectsOfType<Ladder>().Where(l => Vector2.Distance(pos, l.transform.position) < 2.5f)
            .SelectMany(l => new Vector2[] { l.transform.position, l.Destination.transform.position })
            .OrderBy(v => v.y).Cast<Vector2?>().FirstOrDefault();
        SnrTools.Vanish(Player, target, CustomDeathReason.Fall, ladder);
    }
}
