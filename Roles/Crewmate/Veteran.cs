using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] ベテラン。ベントに入ると一定時間警戒し、その間にキルしようとした相手が死ぬ。案は Town of Us の Veteran から</summary>
public sealed class Veteran : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Veteran),
            player => new Veteran(player),
            CustomRoles.Veteran,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            42100,
            SetupOptionItem,
            "vet",
            "#998040"
        );
    public Veteran(PlayerControl player)
    : base(RoleInfo, player)
    {
        remaining = OptionUses.GetInt();
    }
    private static OptionItem OptionUses;
    private static OptionItem OptionDuration;
    private static OptionItem OptionCooldown;
    enum OptionName
    {
        VeteranUses,
        VeteranDuration
    }
    private static void SetupOptionItem()
    {
        OptionCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionDuration = FloatOptionItem.Create(RoleInfo, 11, OptionName.VeteranDuration, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionUses = IntegerOptionItem.Create(RoleInfo, 12, OptionName.VeteranUses, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }
    private int remaining;
    private bool alert;
    private int generation;

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = remaining > 0 ? OptionCooldown.GetFloat() : 255f;
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!alert && remaining > 0)
        {
            remaining--;
            SendRPC();
            alert = true;
            var mine = ++generation;
            Utils.NotifyRoles(SpecifySeer: Player);
            _ = new LateTask(() =>
            {
                if (mine != generation) return;
                alert = false;
                Utils.NotifyRoles(SpecifySeer: Player);
            }, OptionDuration.GetFloat(), "VeteranAlertEnd");
        }
        return false;
    }
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (!alert) return true;
        var killer = info.AttemptKiller;
        PlayerState.GetByPlayerId(killer.PlayerId).DeathReason = CustomDeathReason.Kill;
        killer.SetRealKiller(Player);
        killer.RpcMurderPlayer(killer);
        return false;
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        alert = false;
        generation++;
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || !alert || !Is(seer) || !Is(seen)) return "";
        return Utils.ColorString(RoleInfo.RoleColor, GetString("VeteranAlert"));
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
    public override string GetAbilityButtonText() => GetString("VeteranButton");

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();
}
