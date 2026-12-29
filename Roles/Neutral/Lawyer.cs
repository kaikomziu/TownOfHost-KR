using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] 弁護士。守る相手が勝つと一緒に勝つ。相手が死んだ時は、自分が生き残れば追加勝利。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Lawyer : RoleBase, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Lawyer),
            player => new Lawyer(player),
            CustomRoles.Lawyer,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            53100,
            SetupOptionItem,
            "law",
            "#d4b483"
        );
    public Lawyer(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem CanTargetImpostor;
    private enum OptionName { LawyerCanTargetImpostor }
    private static void SetupOptionItem()
    {
        CanTargetImpostor = BooleanOptionItem.Create(RoleInfo, 10, OptionName.LawyerCanTargetImpostor, true, false);
    }

    private byte targetId = byte.MaxValue;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(targetId);
    }
    public override void ReceiveRPC(MessageReader reader) => targetId = reader.ReadByte();

    public override void Add()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        var list = Main.AllPlayerControls
            .Where(p => p.PlayerId != Player.PlayerId && !p.Is(CustomRoles.GM) && (CanTargetImpostor.GetBool() || !p.Is(CustomRoleTypes.Impostor)))
            .ToArray();
        if (list.Length == 0) return;
        targetId = list[IRandom.Instance.Next(list.Length)].PlayerId;
        SendRPC();
    }
    /// <summary>弁護が成功したか(ほかの勝者が決まった後に呼ぶ)</summary>
    public bool IsCaseWon()
    {
        var target = Utils.GetPlayerById(targetId);
        if (target == null) return false;
        if (CustomWinnerHolder.WinnerIds.Contains(targetId) || CustomWinnerHolder.WinnerRoles.Contains(target.GetCustomRole())) return true;
        return !target.IsAlive() && Player.IsAlive();
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == targetId ? Utils.ColorString(RoleInfo.RoleColor, "♦") : "";
    }
}
