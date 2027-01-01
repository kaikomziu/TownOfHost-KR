using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] ガードマスター。タスクをすべて終えると、決まった回数だけキルを防ぐ。TownOfHost-K の仕様を参考に作り直した。
/// </summary>
public sealed class GuardMaster : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(GuardMaster),
            player => new GuardMaster(player),
            CustomRoles.GuardMaster,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            74300,
            SetupOptionItem,
            "gms",
            "#8fbc8b"
        );
    public GuardMaster(PlayerControl player) : base(RoleInfo, player) { }

    private static OptionItem Guards;
    private enum OptionName { GuardMasterCount }
    private static void SetupOptionItem()
    {
        Guards = IntegerOptionItem.Create(RoleInfo, 10, OptionName.GuardMasterCount, new(1, 15, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);
        Options.OverrideTasksData.Create(RoleInfo, 20);
    }

    private int guards;
    private bool granted;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(guards);
    }
    public override void ReceiveRPC(MessageReader reader) => guards = reader.ReadInt32();

    public override bool OnCompleteTask()
    {
        if (!granted && IsTaskFinished && Player.IsAlive())
        {
            granted = true;
            guards = Guards.GetInt();
            SendRPC();
            Utils.NotifyRoles(SpecifySeer: Player);
        }
        return true;
    }
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || guards <= 0) return true;
        guards--;
        SendRPC();
        info.CanKill = false;
        info.AttemptKiller.SetKillCooldown();
        Logger.Info($"{Player.GetNameWithRole()} がキルを防いだ(残り{guards})", "GuardMaster");
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(guards > 0 ? RoleInfo.RoleColor : Color.gray, $"({guards})");
}
