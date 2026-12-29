using AmongUs.GameOptions;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;
using TownOfHost.Roles.Core;
using static TownOfHost.Translator;

namespace TownOfHost;

/// <summary>
/// [TOH-KR] 開始直後に全員を止めて、役職を画面に大きく出す(提案: TOHL)。
/// 移動を止め、各自の名前を役職の大きな文字に置き換える。
/// 視界を狭くして周りを暗くする(0 にはしない。自分のキャラと文字が隠れないように)。
/// MOD の無い人の分は部屋主が送り、MOD を入れた人は自分の画面で表示する。
/// 真っ暗にできるのは MOD を入れた人の画面だけで、無い人は視界を狭くするまで。
/// </summary>
public static class StartReveal
{
    // 表示中の視界の広さ(自分の周りだけが少し見える)
    private const float DarkVision = 0.25f;
    private static float endTime;

    public static bool Active => Time.time < endTime && GameStates.IsInGame;

    /// <summary>表示中の画面に出す文字(名前の位置に表示する)</summary>
    public static string TextFor(PlayerControl player)
    {
        var role = player.GetCustomRole();
        var text = $"<size=250%>{GetString("StartReveal.Title")}</size>\n"
            + $"<size=420%>{GetString(role.ToString())}</size>\n"
            + $"{player.Data.PlayerName}\n\n\n\n\n"
            + $"<size=180%>{GetString($"{role}Info")}</size>";
        // NotifyRoles と同じく、色指定は <#rrggbb> の形にする
        return Utils.ColorString(Utils.GetRoleColor(role), text).Replace("color=", "");
    }

    /// <summary>部屋主が配る設定を、表示中は「狭い視界・移動停止」にする</summary>
    public static void ApplyGameOptions(IGameOptions opt)
    {
        if (!Active) return;
        opt.SetFloat(FloatOptionNames.CrewLightMod, DarkVision);
        opt.SetFloat(FloatOptionNames.ImpostorLightMod, DarkVision);
        AURoleOptions.PlayerSpeedMod = Main.MinSpeed;
    }

    /// <summary>MOD を入れた人の画面は、黒い幕で真っ暗にして、その上に役職を出す</summary>
    private static void ShowCurtain(float seconds)
    {
        var hud = DestroyableSingleton<HudManager>.Instance;
        if (hud == null || hud.FullScreen == null) return;

        var curtain = Object.Instantiate(hud.FullScreen.gameObject, hud.transform);
        curtain.name = "StartReveal_Curtain";
        var position = curtain.transform.localPosition;
        curtain.transform.localPosition = new(position.x, position.y, -500f);
        var renderer = curtain.GetComponent<SpriteRenderer>();
        renderer.enabled = true;
        renderer.color = Color.black;
        curtain.SetActive(true);

        var text = Object.Instantiate(hud.KillButton.buttonLabelText, hud.transform);
        text.name = "StartReveal_Text";
        var translator = text.GetComponent<TextTranslatorTMP>();
        if (translator != null) Object.Destroy(translator);
        text.transform.localPosition = new(0f, 0f, -501f);
        text.transform.localScale = Vector3.one;
        text.rectTransform.sizeDelta = new(12f, 6f);
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.enableAutoSizing = false;
        text.enableWordWrapping = true;
        text.fontSize = 2f;
        text.color = Color.white;
        text.text = TextFor(PlayerControl.LocalPlayer);
        text.gameObject.SetActive(true);

        // 表示時間が終わるか、試合が終わったら消す
        hud.StartCoroutine(Effects.Lerp(seconds + 1f, new System.Action<float>(t =>
        {
            if (curtain == null || (Active && t < 1f)) return;
            Object.Destroy(curtain);
            if (text != null) Object.Destroy(text.gameObject);
        })));
    }

    private static void Begin()
    {
        if (!Options.StartRoleReveal.GetBool() || Options.CurrentGameMode != CustomGameMode.Standard) return;
        var seconds = Options.StartRoleRevealTime.GetInt();
        endTime = Time.time + seconds;
        ShowCurtain(seconds);
        if (!AmongUsClient.Instance.AmHost) return;

        Utils.SyncAllSettings();
        SendNames();
        // 開始直後の他の処理で上書きされた場合に備えて、もう一度送る
        _ = new LateTask(SendNames, 1.5f, "StartRevealResend");
        _ = new LateTask(End, seconds, "StartRevealEnd");
    }

    private static void SendNames()
    {
        if (!Active) return;
        foreach (var player in Main.AllPlayerControls)
        {
            if (player.IsModClient() || player.Data.Disconnected) continue;
            var sender = CustomRpcSender.Create("StartReveal", Hazel.SendOption.Reliable);
            sender.StartMessage(player.GetClientId());
            sender.RpcSetName(player, TextFor(player), player);
            sender.EndMessage();
            sender.SendMessage();
        }
    }

    private static void End()
    {
        endTime = 0f;
        if (!GameStates.IsInGame) return;
        Utils.SyncAllSettings();
        Utils.NotifyRoles(NoCache: true);
    }

    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.OnDestroy))]
    private static class IntroEndPatch
    {
        // 役職ごとの開始処理(速度などの設定)が済んでから始める
        [HarmonyPriority(Priority.Low)]
        public static void Postfix()
        {
            if (GameStates.IsInGame) Begin();
        }
    }
}
