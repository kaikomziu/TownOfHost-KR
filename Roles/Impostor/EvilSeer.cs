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
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] イビルシーア。誰かが死ぬと画面が光り、死んだ場所の方向がわかる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class EvilSeer : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(EvilSeer),
            player => new EvilSeer(player),
            CustomRoles.EvilSeer,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            70100,
            null,
            "esr"
        );
    public EvilSeer(PlayerControl player) : base(RoleInfo, player)
    { }

    private readonly HashSet<byte> known = new();
    private readonly List<Vector2> souls = new();
    private float wait;

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !player.IsAlive()) return;
        wait -= Time.fixedDeltaTime;
        if (wait > 0f) return;
        wait = 0.5f;
        var changed = false;
        foreach (var pc in Main.AllPlayerControls)
        {
            if (pc.IsAlive() || pc.Is(CustomRoles.GM) || !known.Add(pc.PlayerId)) continue;
            souls.Add(pc.transform.position);
            changed = true;
        }
        if (changed) Player.KillFlash();
        if (souls.Count > 0) Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void OnStartMeeting() => souls.Clear();
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen) || !Player.IsAlive()) return "";
        return Utils.ColorString(Palette.ImpostorRed, string.Concat(souls.Select(s => RoleTools.Arrow(Player.GetTruePosition(), s))));
    }
}
