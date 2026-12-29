using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] パン屋。生きていると、会議でパンが焼けたことが全員に知らされる。SuperNewRoles の Bakery から。
/// SNR は追放画面に出すが、ホストだけの MOD では出せないので、会議の始まりのチャットにした。
/// </summary>
public sealed class Bakery : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Bakery),
            player => new Bakery(player),
            CustomRoles.Bakery,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            43300,
            null,
            "bak",
            "#00ff00"
        );
    public Bakery(PlayerControl player) : base(RoleInfo, player) { }

    public override string MeetingAddMessage()
    {
        // パン屋が何人いても、知らせは1回だけ
        var first = Main.AllAlivePlayerControls.FirstOrDefault(p => p.Is(CustomRoles.Bakery));
        if (first == null || first.PlayerId != Player.PlayerId) return "";
        return GetString(IRandom.Instance.Next(10) == 0 ? "BakeryMessageRare" : "BakeryMessage");
    }
}
