using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] ベクター。決まった回数ベントに入ると単独勝利。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Vector : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Vector),
            player => new Vector(player),
            CustomRoles.Vector,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Neutral,
            64100,
            SetupOptionItem,
            "vec31",
            "#ff6f00"
        );
    public Vector(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }
    private static OptionItem Cooldown;
    private static OptionItem VectorCount;
    private enum OptionName { VectorCount }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        VectorCount = IntegerOptionItem.Create(RoleInfo, 11, OptionName.VectorCount, new(5, 60, 1), 20, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int count;
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return true;
        count++;
        Utils.NotifyRoles(SpecifySeer: Player);
        if (count >= VectorCount.GetInt() && CustomWinnerHolder.WinnerTeam == CustomWinner.Default)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Vector);
            CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
        }
        return true;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(RoleInfo.RoleColor, $"({count}/{VectorCount.GetInt()})");
}
