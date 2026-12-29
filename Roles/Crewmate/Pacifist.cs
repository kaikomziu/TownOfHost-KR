using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 平和主義者。ベントを押すと、全員のキルクールを最初からにする。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Pacifist : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Pacifist),
            player => new Pacifist(player),
            CustomRoles.Pacifist,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            62000,
            SetupOptionItem,
            "pac10",
            "#d8f3dc"
        );
    public Pacifist(PlayerControl player) : base(RoleInfo, player)
    { remaining = PacifistUses.GetInt(); }
    private static OptionItem Cooldown;
    private static OptionItem PacifistUses;
    private enum OptionName { PacifistUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        PacifistUses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.PacifistUses, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    private string note = "";
    private int noteId;
    private void Show(string text, float seconds = 8f)
    {
        note = text;
        SendNote();
        Utils.NotifyRoles(SpecifySeer: Player);
        var current = ++noteId;
        _ = new LateTask(() =>
        {
            if (current != noteId) return;
            note = "";
            SendNote();
            Utils.NotifyRoles(SpecifySeer: Player);
        }, seconds, "RoleNote");
    }
    private void SendNote()
    {
        using var sender = CreateSender();
        sender.Writer.Write(note);
    }
    public override void ReceiveRPC(MessageReader reader) => note = reader.ReadString();
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return !isForMeeting && Is(seer) && Is(seen) && note != "" ? $"\n<color=#ffffff>{note}</color>" : "";
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!AmongUsClient.Instance.AmHost || remaining <= 0 || !Player.IsAlive()) return false;
        remaining--;
        foreach (var pc in Main.AllAlivePlayerControls)
            if (pc.Is(CustomRoleTypes.Impostor) || pc.GetRoleClass() is IKiller { IsKiller: true })
                pc.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");

}
