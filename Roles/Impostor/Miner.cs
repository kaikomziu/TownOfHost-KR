using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] マイナー。能力ボタンで、最後に入ったベントの場所へ戻る。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Miner : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Miner),
            player => new Miner(player),
            CustomRoles.Miner,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            46300,
            SetupOptionItem,
            "mnr"
        );
    public Miner(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();

    private Vector2? ventPosition;

    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        foreach (var vent in ShipStatus.Instance.AllVents)
            if (vent.Id == ventId)
                ventPosition = (Vector2)vent.transform.position + new Vector2(0f, 0.3636f);
        return true;
    }
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || ventPosition == null || !RoleTools.CanMove(Player)) return;
        ResetCooldown = true;
        Player.RpcSnapToForced(ventPosition.Value);
    }
    public override string GetAbilityButtonText() => GetString("MinerButton");
}
