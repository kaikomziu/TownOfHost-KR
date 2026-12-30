using System.Collections.Generic;
using UnityEngine;

namespace TownOfHost
{
    // [TOH-KR] /kf。キルフラッシュで画面を描き直して、暗転したまま戻らないバグを直す
    public static class KillFlashCommand
    {
        private const float Interval = 3f; // 連打で何度も光らないようにする間隔(秒)
        private static readonly Dictionary<byte, float> lastUsed = new();

        /// <summary>打った本人の画面だけを光らせる(ホストが呼ぶ)</summary>
        public static void Self(PlayerControl player)
        {
            if (!GameStates.IsInTask)
            {
                Utils.SendMessage("/kf は、試合中(会議の外)で使えます。", player.PlayerId);
                return;
            }
            if (lastUsed.TryGetValue(player.PlayerId, out var time) && Time.time >= time && Time.time - time < Interval) return;
            lastUsed[player.PlayerId] = Time.time;
            Logger.Info($"{player.GetNameWithRole()} の画面を描き直し", "KillFlashCommand");
            player.KillFlash();
        }

        /// <summary>全員の画面を光らせる(ホストが打った時)</summary>
        public static void All()
        {
            if (!GameStates.IsInTask)
            {
                Utils.SendMessage("/kf は、試合中(会議の外)で使えます。", PlayerControl.LocalPlayer.PlayerId);
                return;
            }
            Logger.Info("全員の画面を描き直し", "KillFlashCommand");
            foreach (var pc in Main.AllPlayerControls) pc.KillFlash();
        }
    }
}
