using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 雪だるま。時間がたつと溶けて視界が狭くなる。止まっていると 2 倍の速さで溶ける。タスクを全部終えると元に戻る。
/// TownOfHost-Fun の仕様を参考に作り直した。
/// </summary>
public sealed class Snowman : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Snowman),
            player => new Snowman(player),
            CustomRoles.Snowman,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            45200,
            SetupOptionItem,
            "snm",
            "#cfe8ff"
        );
    public Snowman(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem MaxVision;
    private static OptionItem MinVision;
    private static OptionItem MeltTime;
    private enum OptionName { SnowmanMaxVision, SnowmanMinVision, SnowmanMeltTime }
    private static void SetupOptionItem()
    {
        MaxVision = FloatOptionItem.Create(RoleInfo, 10, OptionName.SnowmanMaxVision, new(0.25f, 5f, 0.25f), 1.25f, false)
            .SetValueFormat(OptionFormat.Multiplier);
        MinVision = FloatOptionItem.Create(RoleInfo, 11, OptionName.SnowmanMinVision, new(0.05f, 5f, 0.05f), 0.15f, false)
            .SetValueFormat(OptionFormat.Multiplier);
        MeltTime = FloatOptionItem.Create(RoleInfo, 12, OptionName.SnowmanMeltTime, new(30f, 900f, 30f), 240f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private float melted;
    private float sent;
    private Vector2 last;

    private float Vision => IsTaskFinished ? MaxVision.GetFloat()
        : Mathf.Lerp(MaxVision.GetFloat(), MinVision.GetFloat(), melted / MeltTime.GetFloat());

    public override void ApplyGameOptions(IGameOptions opt) => opt.SetFloat(FloatOptionNames.CrewLightMod, Vision);
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || StartReveal.Active || !player.IsAlive() || IsTaskFinished) return;
        var now = (Vector2)player.transform.position;
        var moving = Vector2.Distance(now, last) > 0.001f;
        last = now;
        melted = Mathf.Min(MeltTime.GetFloat(), melted + Time.fixedDeltaTime * (moving ? 1f : 2f));
        // 視界は少し変わるごとに送り直す
        if (Mathf.Abs(Vision - sent) < 0.05f) return;
        sent = Vision;
        player.MarkDirtySettings();
        player.SyncSettings();
    }
    public override bool OnCompleteTask()
    {
        if (AmongUsClient.Instance.AmHost && IsTaskFinished) Player.MarkDirtySettings();
        return true;
    }
}
