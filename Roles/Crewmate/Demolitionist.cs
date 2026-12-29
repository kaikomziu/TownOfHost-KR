using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 爆破解体者。自分を殺した相手は、決まった秒数のうちにベントに入らないと死ぬ。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Demolitionist : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Demolitionist),
            player => new Demolitionist(player),
            CustomRoles.Demolitionist,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            46200,
            SetupOptionItem,
            "dml",
            "#e07a3f"
        );
    public Demolitionist(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Fuse;
    private enum OptionName { DemolitionistFuse }
    private static void SetupOptionItem()
    {
        Fuse = FloatOptionItem.Create(RoleInfo, 10, OptionName.DemolitionistFuse, new(2f, 30f, 1f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private byte killerId = byte.MaxValue;
    private float timer;

    public override void Add() => CustomRoleManager.MarkOthers.Add(Mark);
    public override void OnDestroy() => CustomRoleManager.MarkOthers.Remove(Mark);

    public override void OnMurderPlayerAsTarget(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        var killer = info.AttemptKiller;
        killerId = killer.PlayerId;
        timer = Fuse.GetFloat();
        killer.KillFlash();
        Utils.NotifyRoles(SpecifySeer: killer);
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || killerId == byte.MaxValue) return;
        var killer = Utils.GetPlayerById(killerId);
        // ベントに逃げ込めば助かる
        if (killer == null || !killer.IsAlive() || killer.inVent)
        {
            Clear();
            return;
        }
        timer -= Time.fixedDeltaTime;
        if (timer > 0f) return;
        Clear();
        PlayerState.GetByPlayerId(killer.PlayerId).DeathReason = CustomDeathReason.Bombed;
        killer.SetRealKiller(Player);
        killer.RpcMurderPlayer(killer);
    }
    private void Clear()
    {
        var killer = Utils.GetPlayerById(killerId);
        killerId = byte.MaxValue;
        if (killer != null) Utils.NotifyRoles(SpecifySeer: killer);
    }
    // 会議が始まったら不発
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target) => killerId = byte.MaxValue;
    private string Mark(PlayerControl seer, PlayerControl seen, bool isForMeeting)
    {
        seen ??= seer;
        return !isForMeeting && seer.PlayerId == killerId && seen.PlayerId == killerId
            ? Utils.ColorString(RoleInfo.RoleColor, GetString("DemolitionistWarning")) : "";
    }
}
