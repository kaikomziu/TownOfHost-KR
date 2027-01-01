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
/// [TOH-KR] 裏切り者。ゲーム開始時に対象が決まる。対象が負けて、自分が生きていれば追加勝利。TownOfHost-K の仕様を参考に作り直した。
/// </summary>
public sealed class Turncoat : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Turncoat),
            player => new Turncoat(player),
            CustomRoles.Turncoat,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            75700,
            SetupOptionItem,
            "tc",
            "#8a5a5a"
        );
    public Turncoat(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem CanTargetImpostor;
    private static OptionItem CanTargetNeutral;
    private enum OptionName { TurncoatTargetImpostor, TurncoatTargetNeutral }
    private static void SetupOptionItem()
    {
        CanTargetImpostor = BooleanOptionItem.Create(RoleInfo, 10, OptionName.TurncoatTargetImpostor, false, false);
        CanTargetNeutral = BooleanOptionItem.Create(RoleInfo, 11, OptionName.TurncoatTargetNeutral, false, false);
    }

    private byte targetId = byte.MaxValue;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(targetId);
    }
    public override void ReceiveRPC(MessageReader reader) => targetId = reader.ReadByte();

    public override void OnFixedUpdate(PlayerControl player)
    {
        // 全員の役職が配られた後で対象を決める
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask || targetId != byte.MaxValue || !Player.IsAlive()) return;
        var list = Main.AllAlivePlayerControls.Where(p => p.PlayerId != Player.PlayerId && !p.Is(CustomRoles.GM)
            && p.GetCustomRole().GetCustomRoleTypes() switch
            {
                CustomRoleTypes.Crewmate => true,
                CustomRoleTypes.Neutral => CanTargetNeutral.GetBool(),
                _ => CanTargetImpostor.GetBool(),
            }).ToArray();
        if (list.Length == 0) return;
        targetId = list[IRandom.Instance.Next(list.Length)].PlayerId;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    /// <summary>対象が負けたか(ほかの勝者が決まった後に呼ぶ)</summary>
    public bool IsBetrayalWon()
    {
        if (!Player.IsAlive() || targetId == byte.MaxValue) return false;
        var target = Utils.GetPlayerById(targetId);
        return !CustomWinnerHolder.WinnerIds.Contains(targetId)
            && (target == null || !CustomWinnerHolder.WinnerRoles.Contains(target.GetCustomRole()));
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == targetId ? Utils.ColorString(RoleInfo.RoleColor, "★") : "";
    }
}
