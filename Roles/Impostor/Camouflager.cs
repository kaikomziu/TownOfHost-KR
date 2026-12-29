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

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] カモフラージャー。シェイプシフトのボタンで、一定時間だれが誰か分からなくする。
/// 役職の案は The Other Roles の Camouflager から(コードは新しく作ったもの)。
/// </summary>
public sealed class Camouflager : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Camouflager),
            player => new Camouflager(player),
            CustomRoles.Camouflager,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            42700,
            SetupOptionItem,
            "cm",
            "#ff1919"
        );
    public Camouflager(PlayerControl player)
    : base(RoleInfo, player) { }

    private static OptionItem OptionDuration;
    private static OptionItem OptionCooldown;
    enum OptionName { CamouflagerDuration }
    private static void SetupOptionItem()
    {
        OptionCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionDuration = FloatOptionItem.Create(RoleInfo, 11, OptionName.CamouflagerDuration, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    /// <summary>カモフラージュ中のカモフラージャー</summary>
    private static readonly HashSet<byte> working = new();
    private int generation;
    public static bool Active => working.Count > 0;

    [GameModuleInitializer]
    public static void Init() => working.Clear();

    public override void ApplyGameOptions(IGameOptions opt)
        => AURoleOptions.ShapeshifterCooldown = OptionCooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("CamouflagerButton");
    public override bool OnCheckShapeshift(PlayerControl target, ref bool animate)
    {
        animate = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive()) return false;
        if (!working.Add(Player.PlayerId)) return false;
        Camouflage.CheckCamouflage();
        var mine = ++generation;
        _ = new LateTask(() =>
        {
            if (mine != generation) return;
            Stop();
            Player.RpcResetAbilityCooldown();
        }, OptionDuration.GetFloat(), "CamouflagerEnd");
        return false;
    }
    private void Stop()
    {
        generation++;
        if (working.Remove(Player.PlayerId)) Camouflage.CheckCamouflage();
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (AmongUsClient.Instance.AmHost) Stop();
    }
}
