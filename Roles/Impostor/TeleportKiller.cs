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
/// [TOH-KR] テレポートキラー。変身で相手を選ぶと、相手と位置が入れ替わってキルする。TownOfHost-K の仕様を参考に作り直した。
/// </summary>
public sealed class TeleportKiller : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(TeleportKiller),
            player => new TeleportKiller(player),
            CustomRoles.TeleportKiller,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            75000,
            SetupOptionItem,
            "tpk"
        );
    public TeleportKiller(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Uses;
    private enum OptionName { TeleportKillerUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.TeleportKillerUses, new(1, 15, 1), 2, false)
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
        // 変身はせず、選んだ相手を能力の的にする
        animate = false;
        if (!AmongUsClient.Instance.AmHost || Is(target) || remaining <= 0) return false;
        if (!RoleTools.CanMove(Player) || !RoleTools.CanMove(target) || target.Is(CustomRoleTypes.Impostor)
            || Roles.Neutral.Pelican.IsSwallowed(target.PlayerId)) return false;

        Vector2 from = Player.transform.position;
        Vector2 to = target.transform.position;
        remaining--;
        SendRPC();
        Player.RpcSnapToForced(to);
        target.RpcSnapToForced(from);
        _ = new LateTask(() =>
        {
            if (GameStates.IsInTask && Player.IsAlive() && target.IsAlive()) CustomRoleManager.OnCheckMurder(Player, target);
        }, 0.2f, "TeleportKiller");
        Player.RpcResetAbilityCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
}
