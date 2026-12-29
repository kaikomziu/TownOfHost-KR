using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] エクスプレス。タスクを終えるたびに、少しの間足が速くなる。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Express : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Express),
            player => new Express(player),
            CustomRoles.Express,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            46800,
            SetupOptionItem,
            "exp",
            "#ffd166"
        );
    public Express(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Multiplier;
    private static OptionItem Duration;
    private enum OptionName { ExpressMultiplier, ExpressDuration }
    private static void SetupOptionItem()
    {
        Multiplier = FloatOptionItem.Create(RoleInfo, 10, OptionName.ExpressMultiplier, new(1.25f, 3f, 0.25f), 1.5f, false)
            .SetValueFormat(OptionFormat.Multiplier);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.ExpressDuration, new(1f, 30f, 1f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private bool active;
    private float normalSpeed;
    private int generation;

    private void Boost(float multiplier, float seconds)
    {
        if (active) return;
        active = true;
        normalSpeed = Main.AllPlayerSpeed[Player.PlayerId];
        Main.AllPlayerSpeed[Player.PlayerId] = normalSpeed * multiplier;
        Player.MarkDirtySettings();
        var current = ++generation;
        _ = new LateTask(() => { if (current == generation) Stop(); }, seconds, "SpeedBoost");
    }
    private void Stop()
    {
        if (!active) return;
        active = false;
        generation++;
        Main.AllPlayerSpeed[Player.PlayerId] = normalSpeed;
        Player.MarkDirtySettings();
    }
    public override void OnStartMeeting() => Stop();
    public override bool OnCompleteTask()
    {
        if (AmongUsClient.Instance.AmHost && Player.IsAlive()) Boost(Multiplier.GetFloat(), Duration.GetFloat());
        return true;
    }
}
