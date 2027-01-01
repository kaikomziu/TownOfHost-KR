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
/// [TOH-KR] エスカレーショナー。キルするたびに自分のキルクールが短くなり、全員の足が速くなる。TownOfHost_Y の仕様を参考に作り直した。
/// </summary>
public sealed class Escalationer : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Escalationer),
            player => new Escalationer(player),
            CustomRoles.Escalationer,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            75500,
            SetupOptionItem,
            "esl"
        );
    public Escalationer(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Decrease;
    private static OptionItem SpeedUp;
    private static OptionItem ResetAfterMeeting;
    private enum OptionName { EscalationerDecrease, EscalationerSpeedUp, EscalationerReset }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Decrease = FloatOptionItem.Create(RoleInfo, 11, OptionName.EscalationerDecrease, new(0f, 30f, 0.5f), 3f, false)
            .SetValueFormat(OptionFormat.Seconds);
        SpeedUp = FloatOptionItem.Create(RoleInfo, 12, OptionName.EscalationerSpeedUp, new(0f, 1f, 0.05f), 0.15f, false)
            .SetValueFormat(OptionFormat.Multiplier);
        ResetAfterMeeting = BooleanOptionItem.Create(RoleInfo, 13, OptionName.EscalationerReset, true, false);
    }

    private int kills;
    private readonly List<(byte id, int effect)> effects = new();

    public float CalculateKillCooldown() => Mathf.Max(2.5f, Cooldown.GetFloat() - Decrease.GetFloat() * kills);
    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        kills++;
        Player.ResetKillCooldown();
        Player.SyncSettings();
        if (SpeedUp.GetFloat() <= 0f) return;
        foreach (var pc in Main.AllAlivePlayerControls)
            effects.Add((pc.PlayerId, SpeedEffect.Add(pc, 1f + SpeedUp.GetFloat())));
    }
    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost || !ResetAfterMeeting.GetBool()) return;
        kills = 0;
        foreach (var (id, effect) in effects) SpeedEffect.Remove(Utils.GetPlayerById(id), effect);
        effects.Clear();
        Player.ResetKillCooldown();
        Player.SyncSettings();
    }
}
