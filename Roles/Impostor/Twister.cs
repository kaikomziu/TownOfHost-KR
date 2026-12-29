using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] ツイスター。能力ボタンで、自分以外の全員の位置を入れ替える。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Twister : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Twister),
            player => new Twister(player),
            CustomRoles.Twister,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            47200,
            SetupOptionItem,
            "tws"
        );
    public Twister(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive()) return;
        var movable = Main.AllAlivePlayerControls
            .Where(p => p.PlayerId != Player.PlayerId && RoleTools.CanMove(p) && !Roles.Neutral.Pelican.IsSwallowed(p.PlayerId))
            .ToArray();
        if (movable.Length < 2) return;
        ResetCooldown = true;
        var positions = movable.Select(p => (Vector2)p.transform.position).ToArray();
        // 1 つずらして、全員が必ず別の場所へ行くようにする
        var order = movable.OrderBy(_ => IRandom.Instance.Next(1000)).ToArray();
        var spots = order.Select(p => positions[Array.IndexOf(movable, p)]).ToArray();
        for (var i = 0; i < order.Length; i++)
            order[i].RpcSnapToForced(spots[(i + 1) % spots.Length]);
    }
    public override string GetAbilityButtonText() => GetString("TwisterButton");
}
