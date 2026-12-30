using System;
using AmongUs.Matchmaking;
using HarmonyLib;
using InnerNet;

namespace TownOfHost;

/// <summary>
/// [TOH-KR] 公開ルーム。Among Us 公式の MOD 登録(CurrentModRegistration)で部屋を作ると、公開にでき、
/// 同じ GUID を登録した人の「ゲームを探す」に出る。MOD の無い人は部屋コードで参加する。
/// TownOfHost_L(GPL-3.0)と同じ形: 公式サーバーの部屋にだけ GUID を付け、中身の無い MOD 条件を掃除する。
/// 参考: https://github.com/haru03741-glitch/TownOfHost_L / https://github.com/Innersloth-LLC/AmongUsModdingInformation
/// </summary>
public static class ModOnlyRoom
{
    /// <summary>TownOfHost-KR 固有の ID。変えると前の版の部屋が見えなくなる</summary>
    private const string ModGuid = "ff198f26-2fe2-4c0b-ac94-dc56976d3264";

    private static bool hostPending;
    private static int hostedGameId;

    public static bool Enabled => Main.ModOnlyPublic.Value;

    /// <summary>今いる部屋が、自分が MOD 限定で作った部屋かどうか</summary>
    public static bool IsCurrentRoom
        => AmongUsClient.Instance != null
        && AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame
        && hostedGameId != 0
        && AmongUsClient.Instance.GameId == hostedGameId;

    public static bool CanMakePublic => Main.AllowPublicRoom || IsCurrentRoom;

    private static void Register(bool use)
        => CurrentModRegistration.ModRegistrationGuidString = use && IsOfficialRegion ? ModGuid : string.Empty;

    // 独自サーバーは MOD 登録に対応していないことがあるので、公式サーバーだけにする
    private static bool IsOfficialRegion
    {
        get
        {
            try
            {
                var ping = ServerManager.Instance?.CurrentRegion?.PingServer;
                return string.IsNullOrEmpty(ping) || ping.EndsWith("among.us", StringComparison.OrdinalIgnoreCase);
            }
            catch { return true; }
        }
    }

    /// <summary>設定を切り替えたとき、オンライン画面を開いたとき</summary>
    public static void Apply() => Register(Enabled);

    private static bool IsOnline
        => AmongUsClient.Instance != null && AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame;

    // 部屋を作る・入る・探す直前に登録の有無を決める。ローカルでは登録すると参加できなくなるので外す
    private static void ApplyForConnection() => Register(IsOnline && (Enabled || IsCurrentRoom));

    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.HostGame))]
    private static class HostGamePatch
    {
        public static void Prefix()
        {
            hostPending = IsOnline && Enabled && IsOfficialRegion;
            hostedGameId = 0;
            ApplyForConnection();
        }
    }

    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.JoinGame))]
    private static class JoinGamePatch
    {
        public static void Prefix() => ApplyForConnection();
    }

    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.RequestGameList))]
    private static class RequestGameListPatch
    {
        public static void Prefix() => ApplyForConnection();
    }

    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.GetConnectionData))]
    private static class GetConnectionDataPatch
    {
        public static void Prefix() => ApplyForConnection();
    }

    [HarmonyPatch(typeof(InnerNetServer), nameof(InnerNetServer.StartAsLocalServer))]
    private static class LocalServerPatch
    {
        public static void Prefix() => Register(false);
    }

    [HarmonyPatch(typeof(FindAGameManager), nameof(FindAGameManager.Start))]
    private static class FindAGamePatch
    {
        public static void Prefix() => Apply();
    }

    // GUID を外した後に残る「中身の無い MOD 条件」があると検索が失敗するので取り除く
    [HarmonyPatch(typeof(CurrentModRegistration), nameof(CurrentModRegistration.UpdateFilterSetWithModRegistrationSettings))]
    private static class FilterSetPatch
    {
        public static void Postfix(GameFilterSet __0)
        {
            try
            {
                var filters = __0?.Filters;
                if (filters == null) return;
                for (var i = filters.Count - 1; i >= 0; i--)
                {
                    var filter = filters[i];
                    if (filter != null && filter.OptionType == GameFilter.FILTER_TYPE_MOD && filter.SubFilter == null) filters.RemoveAt(i);
                }
            }
            catch (Exception ex) { Logger.Warn($"MOD の検索条件の掃除に失敗: {ex.Message}", "ModOnlyRoom"); }
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    private static class JoinedPatch
    {
        public static void Postfix()
        {
            if (!hostPending) return;
            hostPending = false;
            hostedGameId = AmongUsClient.Instance.GameId;
            Logger.Info("公開できる部屋を作成", "ModOnlyRoom");
        }
    }
}
