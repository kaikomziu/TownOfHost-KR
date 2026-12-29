using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 会長。ベントに入ると会議を開ける(サボタージュ中は開けない)。TownOfHost_L(元は TOH-Y)の仕様を参考に作り直した。
/// </summary>
public sealed class Chairman : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Chairman),
            player => new Chairman(player),
            CustomRoles.Chairman,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            44700,
            SetupOptionItem,
            "cha",
            "#c9a86a"
        );
    public Chairman(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Uses;
    private enum OptionName { ChairmanUses }
    private static void SetupOptionItem()
    {
        Uses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.ChairmanUses, new(1, 20, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = remaining <= 0 ? 255f : opt.GetInt(Int32OptionNames.EmergencyCooldown);
        AURoleOptions.EngineerInVentMaxTime = 1;
    }
    private static bool IsSabotaged()
        => Utils.IsActive(SystemTypes.Electrical) || Utils.IsActive(SystemTypes.Comms) || Utils.IsActive(SystemTypes.Reactor)
        || Utils.IsActive(SystemTypes.Laboratory) || Utils.IsActive(SystemTypes.LifeSupp) || Utils.IsActive(SystemTypes.HeliSabotage);

    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (remaining <= 0 || IsSabotaged()) return false;
        remaining--;
        SendRPC();
        var user = physics.myPlayer;
        // ベントの処理中に会議を呼ぶと矢印が残るので、少し待つ
        _ = new LateTask(() => user?.ReportDeadBody(null), 0.1f, "Chairman");
        return true;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
    public override string GetAbilityButtonText() => GetString("ChairmanButton");
}
