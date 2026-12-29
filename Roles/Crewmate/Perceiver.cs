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
/// [TOH-KR] 感知者。ベントを押すと、近くにいる殺人者の数がわかる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Perceiver : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Perceiver),
            player => new Perceiver(player),
            CustomRoles.Perceiver,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            61900,
            SetupOptionItem,
            "per9",
            "#cdb4db"
        );
    public Perceiver(PlayerControl player) : base(RoleInfo, player)
    { remaining = PerceiverUses.GetInt(); }
    private static OptionItem Cooldown;
    private static OptionItem PerceiverUses;
    private enum OptionName { PerceiverUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        PerceiverUses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.PerceiverUses, new(1, 15, 1), 3, false)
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
        var count = Main.AllAlivePlayerControls.Count(p => p.PlayerId != Player.PlayerId
            && (p.Is(CustomRoleTypes.Impostor) || p.GetRoleClass() is IKiller { IsKiller: true })
            && Vector2.Distance(p.transform.position, Player.transform.position) <= 5f);
        Show(string.Format(GetString("PerceiverResult"), count));
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");

}
