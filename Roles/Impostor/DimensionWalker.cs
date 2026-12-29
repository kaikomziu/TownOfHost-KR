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

/// <summary>[TOH-KR] ディメンションウォーカー。能力ボタンで穴を 2 つ置くと、少し後からインポスターだけが行き来できる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class DimensionWalker : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(DimensionWalker),
            player => new DimensionWalker(player),
            CustomRoles.DimensionWalker,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            71300,
            SetupOptionItem,
            "dmw"
        );
    public DimensionWalker(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private readonly List<Vector2> holes = new();
    private readonly Dictionary<byte, float> wait = new();
    private float openAt;

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("DimensionWalkerButton");
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        if (holes.Count >= 2) holes.Clear();
        else
        {
            holes.Add(Player.transform.position);
            openAt = Time.time + 5f;
        }
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || holes.Count < 2 || Time.time < openAt) return;
        foreach (var pc in Main.AllAlivePlayerControls.Where(p => p.Is(CustomRoleTypes.Impostor)))
        {
            if (!RoleTools.CanMove(pc) || wait.TryGetValue(pc.PlayerId, out var until) && Time.time < until) continue;
            var pos = pc.GetTruePosition();
            Vector2 to;
            if (Vector2.Distance(pos, holes[0]) < 0.4f) to = holes[1];
            else if (Vector2.Distance(pos, holes[1]) < 0.4f) to = holes[0];
            else continue;
            wait[pc.PlayerId] = Time.time + 5f;
            pc.RpcSnapToForced(to);
        }
    }
    public override string GetProgressText(bool comms = false) => Utils.ColorString(Palette.ImpostorRed, $"({holes.Count}/2)");
}
