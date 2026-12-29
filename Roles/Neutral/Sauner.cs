using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] サウナー。Airship のメインホール → シャワー室 → 展望デッキで順番に過ごすと単独勝利。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Sauner : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Sauner),
            player => new Sauner(player),
            CustomRoles.Sauner,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            71900,
            SetupOptionItem,
            "snr",
            "#e69138"
        );
    public Sauner(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Stay;
    private enum OptionName { SaunerStay }
    private static void SetupOptionItem()
    {
        Stay = FloatOptionItem.Create(RoleInfo, 10, OptionName.SaunerStay, new(2.5f, 30f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private static readonly SystemTypes[] Order = { SystemTypes.MainHall, SystemTypes.Showers, SystemTypes.ViewingDeck };
    private int step;
    private float time;

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !player.IsAlive() || step >= Order.Length) return;
        var room = player.GetPlainShipRoom();
        if (room == null || room.RoomId != Order[step]) { time = 0f; return; }
        time += Time.fixedDeltaTime;
        if (time < Stay.GetFloat()) return;
        time = 0f;
        if (++step < Order.Length) { Utils.NotifyRoles(SpecifySeer: Player); return; }
        CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Sauner);
        CustomWinnerHolder.WinnerIds.Add(player.PlayerId);
    }
    public override string GetProgressText(bool comms = false) => Utils.ColorString(RoleInfo.RoleColor, $"({step}/3)");
}
