using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] ディスパーサー。能力ボタンで、自分以外の全員をあちこちのベントへ飛ばす。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Disperser : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Disperser),
            player => new Disperser(player),
            CustomRoles.Disperser,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            62700,
            SetupOptionItem,
            "dis17"
        );
    public Disperser(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 40f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive()) return;
        ResetCooldown = true;
        var vents = ShipStatus.Instance.AllVents;
        foreach (var pc in Main.AllAlivePlayerControls)
        {
            if (pc.PlayerId == Player.PlayerId || !RoleTools.CanMove(pc) || Roles.Neutral.Pelican.IsSwallowed(pc.PlayerId)) continue;
            var vent = vents[IRandom.Instance.Next(vents.Length)];
            pc.RpcSnapToForced((Vector2)vent.transform.position + new Vector2(0f, 0.3636f));
        }
    }
    public override string GetAbilityButtonText() => GetString("DisperserButton");
}
