using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] エスケーピスト。能力ボタンで今の場所を記録し、次に押すとそこへ戻る。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Escapist : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Escapist),
            player => new Escapist(player),
            CustomRoles.Escapist,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            46400,
            SetupOptionItem,
            "escp"
        );
    public Escapist(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();

    private Vector2? marked;

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !RoleTools.CanMove(Player)) return;
        if (marked == null)
        {
            marked = Player.transform.position;
        }
        else
        {
            Player.RpcSnapToForced(marked.Value);
            marked = null;
            ResetCooldown = true;
        }
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void OnStartMeeting() => marked = null;
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return !isForMeeting && Is(seer) && Is(seen) && marked != null ? Utils.ColorString(Palette.ImpostorRed, "⚑") : "";
    }
    public override string GetAbilityButtonText() => GetString(marked == null ? "EscapistMark" : "EscapistReturn");
}
