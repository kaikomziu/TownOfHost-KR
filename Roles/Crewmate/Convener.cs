using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 召喚士。ベントに入ると、生きている全員を自分の場所へ呼び寄せる。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Convener : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Convener),
            player => new Convener(player),
            CustomRoles.Convener,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            47000,
            SetupOptionItem,
            "cnv",
            "#f4a261"
        );
    public Convener(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Uses;
    private enum OptionName { ConvenerUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.ConvenerUses, new(1, 10, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!AmongUsClient.Instance.AmHost || remaining <= 0) return false;
        remaining--;
        SendRPC();
        Vector2 position = Player.transform.position;
        foreach (var pc in Main.AllAlivePlayerControls)
            if (pc.PlayerId != Player.PlayerId && RoleTools.CanMove(pc) && !Roles.Neutral.Pelican.IsSwallowed(pc.PlayerId))
                pc.RpcSnapToForced(position);
        Utils.NotifyRoles(SpecifySeer: Player);
        return false; // ベントには入らずに呼び寄せる
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
