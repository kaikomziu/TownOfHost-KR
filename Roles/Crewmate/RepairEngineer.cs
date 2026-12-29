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

/// <summary>[TOH-KR] 修理屋。ベントを使うと、どこからでもサボタージュを直せる。 TheOtherRoles(-GM) の仕様を参考に作り直した。</summary>
public sealed class RepairEngineer : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(RepairEngineer),
            player => new RepairEngineer(player),
            CustomRoles.RepairEngineer,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            67600,
            SetupOptionItem,
            "rpe",
            "#3f8ecf"
        );
    public RepairEngineer(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Uses;
    private enum OptionName { RepairEngineerUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.RepairEngineerUses, new(1, 10, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;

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
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!AmongUsClient.Instance.AmHost || remaining <= 0 || !Player.IsAlive() || !Repair()) return true;
        remaining--;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    private static bool Repair()
    {
        var ship = ShipStatus.Instance;
        if (!RoleTools.IsSabotaged()) return false;
        if (Utils.IsActive(SystemTypes.Reactor)) ship.RpcUpdateSystem(SystemTypes.Reactor, ReactorSystemType.ClearCountdown);
        if (Utils.IsActive(SystemTypes.Laboratory)) ship.RpcUpdateSystem(SystemTypes.Laboratory, ReactorSystemType.ClearCountdown);
        if (Utils.IsActive(SystemTypes.LifeSupp)) ship.RpcUpdateSystem(SystemTypes.LifeSupp, LifeSuppSystemType.ClearCountdown);
        if (Utils.IsActive(SystemTypes.HeliSabotage))
        {
            ship.RpcUpdateSystem(SystemTypes.HeliSabotage, (byte)(0 | (int)HeliSabotageSystem.Tags.FixBit));
            ship.RpcUpdateSystem(SystemTypes.HeliSabotage, (byte)(1 | (int)HeliSabotageSystem.Tags.FixBit));
        }
        if (Utils.IsActive(SystemTypes.Comms))
        {
            ship.RpcUpdateSystem(SystemTypes.Comms, 16);
            ship.RpcUpdateSystem(SystemTypes.Comms, 17);
        }
        if (Utils.IsActive(SystemTypes.Electrical))
        {
            var switches = ship.Systems[SystemTypes.Electrical].TryCast<SwitchSystem>();
            if (switches != null)
                for (var i = 0; i < 5; i++)
                    if ((switches.ActualSwitches & (1 << i)) != (switches.ExpectedSwitches & (1 << i)))
                        ship.RpcUpdateSystem(SystemTypes.Electrical, (byte)i);
        }
        return true;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
