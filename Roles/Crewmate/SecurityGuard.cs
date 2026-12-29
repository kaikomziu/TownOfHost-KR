using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] 警備員。ベントを使うと、そのベントをふさいで誰も入れなくする。 TheOtherRoles(-GM) の仕様を参考に作り直した。</summary>
public sealed class SecurityGuard : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SecurityGuard),
            player => new SecurityGuard(player),
            CustomRoles.SecurityGuard,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            67500,
            SetupOptionItem,
            "sgd",
            "#c3c33f"
        );
    public SecurityGuard(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Uses;
    private enum OptionName { SecurityGuardUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.SecurityGuardUses, new(1, 10, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private readonly HashSet<int> sealedVents = new();

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();
    /// <summary>ふさがれたベントか(ホストだけ)</summary>
    public static bool IsSealed(int ventId)
        => CustomRoleManager.AllActiveRoles.Values.Any(r => r is SecurityGuard guard && guard.sealedVents.Contains(ventId));
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!AmongUsClient.Instance.AmHost || remaining <= 0 || !Player.IsAlive() || !sealedVents.Add(ventId)) return false;
        remaining--;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
