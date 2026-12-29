using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] ハンター。誰でも決まった回数だけキルできる。タスクはない。TownOfHost_L(元は TOH-Y)の仕様を参考に作り直した。
/// </summary>
public sealed class Hunter : RoleBase, IKiller, ISchrodingerCatOwner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Hunter),
            player => new Hunter(player),
            CustomRoles.Hunter,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Crewmate,
            44400,
            SetupOptionItem,
            "hu",
            "#d8884a",
            true
        );
    public Hunter(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { shots = ShotLimit.GetInt(); }

    private static OptionItem KillCooldown;
    private static OptionItem ShotLimit;
    private static OptionItem KnowTeam;
    private enum OptionName { HunterShots, HunterKnowTeam }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        ShotLimit = IntegerOptionItem.Create(RoleInfo, 11, OptionName.HunterShots, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
        KnowTeam = BooleanOptionItem.Create(RoleInfo, 12, OptionName.HunterKnowTeam, false, false);
    }

    private int shots;
    private string mark = "";

    public Neutral.SchrodingerCat.TeamType SchrodingerCatChangeTo => Neutral.SchrodingerCat.TeamType.Crew;
    public float CalculateKillCooldown() => CanUseKillButton() ? KillCooldown.GetFloat() : 0f;
    public bool CanUseKillButton() => Player.IsAlive() && shots > 0;
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(shots);
        sender.Writer.Write(mark);
    }
    public override void ReceiveRPC(MessageReader reader) => (shots, mark) = (reader.ReadInt32(), reader.ReadString());

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        if (shots <= 0)
        {
            info.DoKill = false;
            return;
        }
        shots--;
        var target = info.AttemptTarget;
        if (KnowTeam.GetBool())
        {
            if (target.Is(CustomRoleTypes.Impostor)) mark = "◎";
            else if (target.Is(CustomRoleTypes.Neutral)) mark = "▲";
        }
        SendRPC();
        info.AttemptKiller.ResetKillCooldown();
    }
    public override void OnStartMeeting() => mark = "";
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return !isForMeeting && Is(seer) && Is(seen) && mark != "" ? Utils.ColorString(RoleInfo.RoleColor, mark) : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(CanUseKillButton() ? Color.yellow : Color.gray, $"({shots})");
}
