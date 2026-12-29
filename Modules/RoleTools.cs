using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Modules;

/// <summary>[TOH-KR] 追加役職で共通に使う道具</summary>
public static class RoleTools
{
    /// <summary>本人にだけ伝える</summary>
    public static void Tell(PlayerControl player, string title, string text)
    {
        if (player == null) return;
        // 部屋主宛てはネットに送っても自分に届かないので、画面に直接出す
        if (player.AmOwner) HudManager.Instance.Chat.AddChat(player, $"{title}\n{text}");
        else Utils.SendMessage(text, player.PlayerId, title);
    }
    public static string Title(SimpleRoleInfo role)
        => Utils.ColorString(role.RoleColor, $"<b>【{GetString(role.RoleName.ToString())}】</b>");
    public static string Name(byte id) => Utils.GetPlayerById(id)?.Data?.PlayerName ?? "?";
    /// <summary>位置を動かしてよい状態か(ベント・はしご・移動床の上では動かさない)</summary>
    public static bool CanMove(PlayerControl p)
        => p != null && p.IsAlive() && !p.inVent && !p.inMovingPlat && !p.MyPhysics.Animations.IsPlayingAnyLadderAnimation();
}
