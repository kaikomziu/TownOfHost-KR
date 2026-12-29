using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] ボマー。シェイプシフトのボタンで自爆し、近くの人も死ぬ(インポスターは巻き込まない)。案は The Other Roles の Bomber から(コードは新しく作ったもの)</summary>
public sealed class Bomber : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Bomber),
            player => new Bomber(player),
            CustomRoles.Bomber,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            42600,
            SetupOptionItem,
            "bo",
            "#ff1919"
        );
    public Bomber(PlayerControl player)
    : base(RoleInfo, player) { }

    private static OptionItem OptionRadius;
    private static OptionItem OptionCooldown;
    enum OptionName { BomberRadius }
    private static void SetupOptionItem()
    {
        OptionCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionRadius = FloatOptionItem.Create(RoleInfo, 11, OptionName.BomberRadius, new(0.5f, 10f, 0.5f), 2f, false)
            .SetValueFormat(OptionFormat.Multiplier);
    }
    public override void ApplyGameOptions(IGameOptions opt)
        => AURoleOptions.ShapeshifterCooldown = OptionCooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("BomberButton");
    public override bool OnCheckShapeshift(PlayerControl target, ref bool animate)
    {
        animate = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive()) return false;
        var center = Player.GetTruePosition();
        var victims = Main.AllAlivePlayerControls
            .Where(p => p.PlayerId != Player.PlayerId && !p.Is(CustomRoleTypes.Impostor) && !p.Is(CustomRoles.GM)
                && RoleTools.CanMove(p) && Vector2.Distance(center, p.GetTruePosition()) <= OptionRadius.GetFloat())
            .ToArray();
        foreach (var victim in victims)
        {
            PlayerState.GetByPlayerId(victim.PlayerId).DeathReason = CustomDeathReason.Bombed;
            victim.SetRealKiller(Player);
            victim.RpcMurderPlayer(victim);
        }
        PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Suicide;
        Player.SetRealKiller(Player);
        Player.RpcMurderPlayer(Player);
        Utils.NotifyRoles();
        return false;
    }
}
