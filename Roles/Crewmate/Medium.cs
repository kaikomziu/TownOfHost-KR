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

/// <summary>[TOH-KR] 霊媒師。会議の始めに、新しく死んだ人の役職が本人にだけ分かる。案は The Other Roles / Town of Us の Medium から</summary>
public sealed class Medium : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Medium),
            player => new Medium(player),
            CustomRoles.Medium,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            42200,
            null,
            "md",
            "#a1a5ff"
        );
    public Medium(PlayerControl player)
    : base(RoleInfo, player) { }

    private readonly HashSet<byte> known = new();

    public override void OnStartMeeting()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return;
        var lines = new List<string>();
        foreach (var (id, state) in PlayerState.AllPlayerStates)
        {
            if (!state.IsDead || !known.Add(id)) continue;
            lines.Add($"{RoleTools.Name(id)}: {Utils.GetRoleName(state.MainRole)}");
        }
        if (lines.Count == 0) return;
        var text = string.Join("\n", lines);
        _ = new LateTask(() => RoleTools.Tell(Player, RoleTools.Title(RoleInfo), text), 6f, "MediumTell");
    }
}
