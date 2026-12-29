using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 見送り人。追放された人がインポスターだったかどうかが、次の会議まで本人にだけ表示される。
/// TownOfHost_L(元は TOH-Y)の仕様を参考に作り直した。
/// </summary>
public sealed class SeeingOff : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SeeingOff),
            player => new SeeingOff(player),
            CustomRoles.SeeingOff,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            44600,
            null,
            "so",
            "#9fd6c8"
        );
    public SeeingOff(PlayerControl player) : base(RoleInfo, player)
    { }

    private string result = "";

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(result);
    }
    public override void ReceiveRPC(MessageReader reader) => result = reader.ReadString();

    public override void OnExileWrapUp(NetworkedPlayerInfo exiled, ref bool DecidedWinner)
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive() || exiled.PlayerId == Player.PlayerId) return;
        var isImpostor = PlayerState.GetByPlayerId(exiled.PlayerId).MainRole.IsImpostor();
        result = string.Format(GetString(isImpostor ? "SeeingOffImpostor" : "SeeingOffNotImpostor"), RoleTools.Name(exiled.PlayerId));
        SendRPC();
    }
    public override void OnStartMeeting() => result = "";
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return !isForMeeting && Is(seer) && Is(seen) && result != "" ? Utils.ColorString(RoleInfo.RoleColor, "\n" + result) : "";
    }
}
