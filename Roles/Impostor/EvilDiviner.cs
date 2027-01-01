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
/// [TOH-KR] 占いインポスター。キルボタン 1 回で相手の役職を占い、2 回続けて押すとキルする。TownOfHost_Y の仕様を参考に作り直した。
/// </summary>
public sealed class EvilDiviner : RoleBase, IImpostor, IDoubleTrigger
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(EvilDiviner),
            player => new EvilDiviner(player),
            CustomRoles.EvilDiviner,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            75100,
            SetupOptionItem,
            "evd"
        );
    public EvilDiviner(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Uses;
    private enum OptionName { EvilDivinerUses }
    private static void SetupOptionItem()
    {
        Uses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.EvilDivinerUses, new(1, 15, 1), 5, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private readonly HashSet<byte> revealed = new();

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
        sender.Writer.Write(string.Join(",", revealed));
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        remaining = reader.ReadInt32();
        revealed.Clear();
        foreach (var s in reader.ReadString().Split(','))
            if (byte.TryParse(s, out var id)) revealed.Add(id);
    }

    public override void Add() => Player.AddDoubleTrigger();
    public bool SingleAction(PlayerControl killer, PlayerControl target)
    {
        if (remaining <= 0 || !revealed.Add(target.PlayerId)) return false;
        remaining--;
        SendRPC();
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public bool DoubleAction(PlayerControl killer, PlayerControl target) => true;
    public bool NeedsDoubleTrigger(PlayerControl target) => remaining > 0 && !revealed.Contains(target.PlayerId);
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (!Is(seer) || !Player.IsAlive() || !revealed.Contains(seen.PlayerId)) return "";
        var role = seen.GetCustomRole();
        return Utils.ColorString(Utils.GetRoleColor(role), $"[{GetString(role.ToString())}]");
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
