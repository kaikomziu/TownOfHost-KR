using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] ラブカッター。キルされそうになると防いで数える。決まった回数になると単独勝利。TownOfHost_Y の仕様を参考に作り直した。
/// </summary>
public sealed class LoveCutter : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(LoveCutter),
            player => new LoveCutter(player),
            CustomRoles.LoveCutter,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            76300,
            SetupOptionItem,
            "lct",
            "#c71585"
        );
    public LoveCutter(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem WinCount;
    private enum OptionName { LoveCutterWinCount }
    private static void SetupOptionItem()
    {
        WinCount = IntegerOptionItem.Create(RoleInfo, 10, OptionName.LoveCutterWinCount, new(1, 10, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int count;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(count);
    }
    public override void ReceiveRPC(MessageReader reader) => count = reader.ReadInt32();

    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide) return true;
        var killer = info.AttemptKiller;
        info.CanKill = false;
        killer.SetKillCooldown();
        count++;
        SendRPC();
        NameColorManager.Add(Player.PlayerId, killer.PlayerId);
        Utils.NotifyRoles(SpecifySeer: Player);
        if (count >= WinCount.GetInt())
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.LoveCutter);
            CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
        }
        return false;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(RoleInfo.RoleColor, $"({count}/{WinCount.GetInt()})");
}
