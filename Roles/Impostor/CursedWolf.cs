using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] 呪狼。キルされそうになると防いで、相手を呪殺する(回数制限あり)。TownOfHost_L(元は TOH-Y)の仕様を参考に作り直した。
/// </summary>
public sealed class CursedWolf : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(CursedWolf),
            player => new CursedWolf(player),
            CustomRoles.CursedWolf,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            44800,
            SetupOptionItem,
            "cw"
        );
    public CursedWolf(PlayerControl player) : base(RoleInfo, player)
    { remaining = MaxCurses.GetInt(); }

    private static OptionItem MaxCurses;
    private enum OptionName { CursedWolfUses }
    private static void SetupOptionItem()
    {
        MaxCurses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.CursedWolfUses, new(1, 15, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || remaining <= 0) return true;
        remaining--;
        SendRPC();
        var killer = info.AttemptKiller;
        Logger.Info($"{Player.GetNameWithRole()} が {killer.GetNameWithRole()} を呪殺(残り{remaining})", "CursedWolf");
        PlayerState.GetByPlayerId(killer.PlayerId).DeathReason = CustomDeathReason.Spell;
        killer.SetRealKiller(Player);
        killer.RpcMurderPlayer(killer);
        // 呪殺したら、自分のキルクールは半分になる
        Player.SetKillCooldown(Main.AllPlayerKillCooldown[Player.PlayerId] / 2f);
        return false;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
}
