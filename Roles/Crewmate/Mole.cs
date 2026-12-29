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
/// [TOH-KR] モグラ。ベントを押すと、どこかのベントの場所へ移動する。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Mole : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Mole),
            player => new Mole(player),
            CustomRoles.Mole,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            62100,
            SetupOptionItem,
            "mol11",
            "#a98467"
        );
    public Mole(PlayerControl player) : base(RoleInfo, player)
    { remaining = MoleUses.GetInt(); }
    private static OptionItem Cooldown;
    private static OptionItem MoleUses;
    private enum OptionName { MoleUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
        MoleUses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.MoleUses, new(1, 15, 1), 5, false)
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
        var vents = ShipStatus.Instance.AllVents;
        var vent = vents[IRandom.Instance.Next(vents.Length)];
        var to = (Vector2)vent.transform.position + new Vector2(0f, 0.3636f);
        _ = new LateTask(() => Player.RpcSnapToForced(to), 0.7f, "Mole");
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");

}
