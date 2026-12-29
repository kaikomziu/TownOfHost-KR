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

/// <summary>[TOH-KR] 忘れ物係。タスクを終えるたびに、死体が出た部屋が 1 つ分かる</summary>
public sealed class Collector : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Collector),
            player => new Collector(player),
            CustomRoles.Collector,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            42300,
            null,
            "cl",
            "#c8a165"
        );
    public Collector(PlayerControl player)
    : base(RoleInfo, player)
    {
        CustomRoleManager.OnMurderPlayerOthers.Add(OnMurderPlayerOthers);
    }
    private readonly Queue<string> unknown = new();
    private readonly List<string> found = new();

    private void OnMurderPlayerOthers(MurderInfo info)
    {
        var room = info.AttemptTarget.GetPlainShipRoom();
        unknown.Enqueue(room == null
            ? GetString("CollectorHallway")
            : DestroyableSingleton<TranslationController>.Instance.GetString(room.RoomId));
    }
    public override bool OnCompleteTask()
    {
        if (AmongUsClient.Instance.AmHost && Player.IsAlive() && unknown.Count > 0)
        {
            found.Add(unknown.Dequeue());
            Utils.NotifyRoles(SpecifySeer: Player);
        }
        return true;
    }
    // 会議で死体が片付くので、表示も消す
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        unknown.Clear();
        found.Clear();
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || found.Count == 0 || !Is(seer) || !Is(seen)) return "";
        return Utils.ColorString(RoleInfo.RoleColor, string.Format(GetString("CollectorFound"), string.Join(", ", found)));
    }
}
