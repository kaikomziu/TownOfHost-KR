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
    /// <summary>占いで人狼に見えるか(大狼は人間に、狼憑きは人狼に見える)</summary>
    public static bool LooksWolf(PlayerControl p)
        => Roles.Impostor.Framer.IsFramed(p.PlayerId) || p.Is(CustomRoles.Wolfish) || p.Is(CustomRoles.ModifierHauntedWolf) || p.Is(CustomRoles.Werewolf) || (p.Is(CustomRoleTypes.Impostor) && !p.Is(CustomRoles.AlphaWolf));
    /// <summary>何かのサボタージュが起きているか</summary>
    public static bool IsSabotaged()
        => Utils.IsActive(SystemTypes.Reactor) || Utils.IsActive(SystemTypes.Electrical) || Utils.IsActive(SystemTypes.Laboratory)
        || Utils.IsActive(SystemTypes.Comms) || Utils.IsActive(SystemTypes.LifeSupp) || Utils.IsActive(SystemTypes.HeliSabotage);
    public static string Name(byte id) => Utils.GetPlayerById(id)?.Data?.PlayerName ?? "?";
    /// <summary>自分から見た方向の矢印</summary>
    public static string Arrow(Vector2 from, Vector2 to)
    {
        var dir = to - from;
        if (dir.magnitude < 2) return "・";
        // 上を 0 番にして、時計回りに 45 度ずつ
        var angle = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        return "↑↗→↘↓↙←↖".Substring(Mathf.RoundToInt(angle / 45f + 8) % 8, 1);
    }
    /// <summary>位置を動かしてよい状態か(ベント・はしご・移動床の上では動かさない)</summary>
    public static bool CanMove(PlayerControl p)
        => p != null && p.IsAlive() && !p.inVent && !p.inMovingPlat && !p.MyPhysics.Animations.IsPlayingAnyLadderAnimation();
}
