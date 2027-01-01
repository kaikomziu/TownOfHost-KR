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
/// [TOH-KR] チェイサー。変身で相手を選ぶと、その人に一番近いベントから飛び出す。TownOfHost_Y の仕様を参考に作り直した。
/// </summary>
public sealed class Chaser : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Chaser),
            player => new Chaser(player),
            CustomRoles.Chaser,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            75300,
            SetupOptionItem,
            "chs"
        );
    public Chaser(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Uses;
    private enum OptionName { ChaserUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.ChaserUses, new(1, 20, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.ShapeshifterCooldown = Cooldown.GetFloat();
    public override bool OnCheckShapeshift(PlayerControl target, ref bool animate)
    {
        animate = false;
        if (!AmongUsClient.Instance.AmHost || Is(target) || remaining <= 0 || !RoleTools.CanMove(Player) || !target.IsAlive()) return false;
        Vector2 to = target.transform.position;
        var vent = ShipStatus.Instance.AllVents.OrderBy(v => Vector2.Distance(to, v.transform.position)).FirstOrDefault();
        if (vent == null) return false;
        remaining--;
        SendRPC();
        Player.MyPhysics.RpcExitVent(vent.Id);
        Player.RpcResetAbilityCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
}
