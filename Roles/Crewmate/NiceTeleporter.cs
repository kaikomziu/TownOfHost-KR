using System.Linq;
using AmongUs.GameOptions;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] ナイステレポーター。ベントのボタンを押すと、少し後に生きている全員が、誰か1人の所へ移動する。
/// SuperNewRoles の NiceTeleporter(SHR 版)から。
/// </summary>
public sealed class NiceTeleporter : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(NiceTeleporter),
            player => new NiceTeleporter(player),
            CustomRoles.NiceTeleporter,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            43400,
            SetupOptionItem,
            "ntp",
            "#3c6cff"
        );
    public NiceTeleporter(PlayerControl player) : base(RoleInfo, player) { }

    private static OptionItem Cooldown;
    private static OptionItem WaitingTime;
    private enum OptionName { TeleporterWaitingTime }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(5f, 120f, 5f), 45f, false)
            .SetValueFormat(OptionFormat.Seconds);
        WaitingTime = FloatOptionItem.Create(RoleInfo, 11, OptionName.TeleporterWaitingTime, new(0f, 10f, 1f), 3f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private static bool pending;
    private static int generation; // 会議をまたいだ予約を無効にする
    private float lastUse = float.MinValue;

    public override void Add()
    {
        pending = false;
        generation++;
        CustomRoleManager.MarkOthers.Add(GetMarkOthers);
    }
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (pending || Time.time - lastUse < Cooldown.GetFloat()) return false;
        lastUse = Time.time;
        pending = true;
        var current = ++generation;
        Utils.NotifyRoles();
        _ = new LateTask(() => Teleport(current), WaitingTime.GetFloat() + 0.5f, "NiceTeleporter");
        return false;
    }
    public override void OnStartMeeting()
    {
        pending = false;
        generation++;
    }
    private static void Teleport(int current)
    {
        if (current != generation || !GameStates.IsInTask) return;
        pending = false;
        var movable = Main.AllAlivePlayerControls.Where(p => RoleTools.CanMove(p) && !Roles.Neutral.Pelican.IsSwallowed(p.PlayerId)).ToArray();
        if (movable.Length > 0)
        {
            var goal = movable[IRandom.Instance.Next(movable.Length)];
            Vector2 position = goal.transform.position;
            Logger.Info($"{goal.GetNameWithRole()} の所へ全員を移動", "NiceTeleporter");
            foreach (var p in movable) p.RpcSnapToForced(position);
        }
        Utils.NotifyRoles();
    }
    private static string GetMarkOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (!pending || isForMeeting || seer.PlayerId != seen.PlayerId) return "";
        return Utils.ColorString(RoleInfo.RoleColor, "\n" + GetString("TeleporterWaiting"));
    }
    public override string GetAbilityButtonText() => GetString("TeleporterButton");
}
