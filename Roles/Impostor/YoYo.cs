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

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] ヨーヨー使い。能力ボタンで場所を記録し、もう一度押すとそこへ飛んで、少し後に元の場所へ戻る。 TheOtherRoles(-GM) の仕様を参考に作り直した。</summary>
public sealed class YoYo : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(YoYo),
            player => new YoYo(player),
            CustomRoles.YoYo,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            68100,
            SetupOptionItem,
            "yoy"
        );
    public YoYo(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Stay;
    private enum OptionName { YoYoStay }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Stay = FloatOptionItem.Create(RoleInfo, 11, OptionName.YoYoStay, new(2.5f, 20f, 2.5f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private Vector2? marked;
    private int trip;

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString(marked == null ? "EscapistMark" : "YoYoButton");
    public override void OnStartMeeting() { marked = null; trip++; }
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        if (!RoleTools.CanMove(Player)) { ResetCooldown = false; return; }
        if (marked == null)
        {
            marked = Player.transform.position;
            ResetCooldown = false;
        }
        else
        {
            Vector2 back = Player.transform.position;
            Player.RpcSnapToForced(marked.Value);
            marked = null;
            var current = ++trip;
            _ = new LateTask(() =>
            {
                if (current == trip && !GameStates.IsMeeting && RoleTools.CanMove(Player)) Player.RpcSnapToForced(back);
            }, Stay.GetFloat(), "YoYo");
        }
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && Is(seen) && !isForMeeting && marked != null ? Utils.ColorString(Palette.ImpostorRed, "⚑") : "";
    }
}
