using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] アンチアドミナー。アドミン・バイタル・ドアログ・カメラの前に人がいるかが分かる。TownOfHost_Y の仕様を参考に作り直した。
/// </summary>
public sealed class AntiAdminer : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(AntiAdminer),
            player => new AntiAdminer(player),
            CustomRoles.AntiAdminer,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            75600,
            SetupOptionItem,
            "aad"
        );
    public AntiAdminer(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem SeeCamera;
    private enum OptionName { AntiAdminerSeeCamera }
    private static void SetupOptionItem()
    {
        SeeCamera = BooleanOptionItem.Create(RoleInfo, 10, OptionName.AntiAdminerSeeCamera, true, false);
    }

    private static readonly (int map, string device, string label)[] Devices =
    {
        (0, "SkeldAdmin", "AntiAdminerAdmin"), (0, "SkeldCamera", "AntiAdminerCamera"),
        (1, "MiraHQAdmin", "AntiAdminerAdmin"), (1, "MiraHQDoorLog", "AntiAdminerDoorLog"),
        (2, "PolusLeftAdmin", "AntiAdminerAdmin"), (2, "PolusRightAdmin", "AntiAdminerAdmin"),
        (2, "PolusCamera", "AntiAdminerCamera"), (2, "PolusVital", "AntiAdminerVital"),
        (4, "AirshipCockpitAdmin", "AntiAdminerAdmin"), (4, "AirshipRecordsAdmin", "AntiAdminerAdmin"),
        (4, "AirshipCamera", "AntiAdminerCamera"), (4, "AirshipVital", "AntiAdminerVital"),
    };
    private string watching = "";
    private float timer;

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask) return;
        timer += Time.fixedDeltaTime;
        if (timer < 0.25f) return;
        timer = 0f;
        var labels = new List<string>();
        if (Player.IsAlive())
        {
            foreach (var (map, device, label) in Devices)
            {
                if (map != Main.NormalOptions.MapId || labels.Contains(label)) continue;
                if (label == "AntiAdminerCamera" && !SeeCamera.GetBool()) continue;
                if (!DisableDevice.DevicePos.TryGetValue(device, out var pos)) continue;
                if (Main.AllAlivePlayerControls.Any(p => p.PlayerId != Player.PlayerId && !p.inVent
                    && Vector2.Distance(p.GetTruePosition(), pos) <= DisableDevice.UsableDistance()))
                    labels.Add(label);
            }
        }
        var next = string.Concat(labels.Select(l => "★" + GetString(l)));
        if (next == watching) return;
        watching = next;
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen) || watching == "") return "";
        return Utils.ColorString(Palette.ImpostorRed, watching);
    }
}
