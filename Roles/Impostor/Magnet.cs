using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] 磁石。ペットを撫でると、生きている全員を自分の場所に引き寄せる。
/// </summary>
public sealed class Magnet : PetAbilityRole, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Magnet),
            player => new Magnet(player),
            CustomRoles.Magnet,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            73400,
            SetupOptionItem,
            "mgn"
        );
    public Magnet(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Uses;
    private enum OptionName { MagnetUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.MagnetUses, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool CanUsePet => remaining > 0;
    protected override bool UseAbility()
    {
        if (!RoleTools.CanMove(Player)) return false;
        remaining--;
        using (var sender = CreateSender()) sender.Writer.Write(remaining);
        var position = (Vector2)Player.transform.position;
        foreach (var target in Main.AllAlivePlayerControls)
            if (target.PlayerId != Player.PlayerId && RoleTools.CanMove(target))
                target.RpcSnapToForced(position);
        Utils.NotifyRoles(SpecifySeer: Player);
        return true;
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
}
