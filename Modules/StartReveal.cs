using AmongUs.GameOptions;
using System.Text;
using HarmonyLib;
using Hazel;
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
/// MOD の無い人の画面は、名前に大きな黒いブロックを入れて塗りつぶす。影があると名前の文字が隠れるので、表示中は視界を広げる。
/// 黒いブロックを使う見せ方は TownOfHost_L(haru03741-glitch, GPL-3.0)の Modules/IntroRolePage.cs を参考にした。
/// </summary>
public static class StartReveal
{
    private static float endTime;
    private static float holdUntil;

    public static bool Active => Time.time < endTime && GameStates.IsInGame;

    /// <summary>
    /// 試合の終了判定を待たせる間(部屋主だけ)。表示中に試合が終わると、MOD の無い人の名前が
    /// 黒い画面の文字のまま戻らず、画面が固まったように見える。名前を戻して届くまで待つ。
    /// </summary>
    public static bool Holding => Time.time < holdUntil && GameStates.IsInGame;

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

    /// <summary>部屋主が配る設定を、表示中は「広い視界・移動停止」にする</summary>
    public static void ApplyGameOptions(IGameOptions opt)
    {
        if (!Active) return;
        opt.SetFloat(FloatOptionNames.CrewLightMod, 5f);
        opt.SetFloat(FloatOptionNames.ImpostorLightMod, 5f);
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

        holdUntil = endTime + 1.5f;
        Utils.SyncAllSettings();
        // MOD の無い人の役職の演出が部屋主より少し遅れても出るように、間をおいて送り、名前はもう一度送る
        _ = new LateTask(SendNames, 0.5f, "StartRevealShow");
        _ = new LateTask(SendNames, 1.5f, "StartRevealResend");
        _ = new LateTask(End, seconds, "StartRevealEnd");
    }

    private static bool IsTarget(PlayerControl player) =>
        !player.IsModClient() && !player.Data.Disconnected && !player.Data.IsDead && player.GetClientId() >= 0;

    private static void SendNames()
    {
        if (!Active) return;
        foreach (var player in Main.AllPlayerControls)
        {
            if (!IsTarget(player)) continue;
            Send(player, writer =>
            {
                WriteName(writer, player, VanillaScreen(player.GetCustomRole()));
                // 他の人の名前が黒い画面の手前に出ないように消しておく
                foreach (var other in Main.AllPlayerControls)
                    if (other != player && !other.Data.Disconnected) WriteName(writer, other, "<size=0>.");
            });
        }
    }

    /// <summary>MOD の無い人向けの画面。名前の位置から、黒い背景と 3 行の文字を組み立てる</summary>
    private static string VanillaScreen(CustomRoles role)
    {
        var color = Utils.GetRoleColor(role);
        var light = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
        // 黒い背景で読めるように、暗い色は明るくする
        if (light < 0.5f && color.maxColorComponent < 0.9f) color = Color.Lerp(color, Color.white, (0.5f - light) / (1f - light));

        // 黒い背景と文字を同じ日本語フォントにする。フォントが分かれると別々に描かれ、背景が文字の手前に出て文字が欠ける
        // (TownOfHost_L の Modules/IntroRolePage.cs と同じ指定)
        var head = "<font=\"NotoSansJP-Regular SDF\"><line-height=0><size=12000%><#000000>█</color></size><br>"
            + $"<#{ColorUtility.ToHtmlStringRGB(color)}>"
            + Line(GetString("StartReveal.Title"), 357, 40.3f)
            + Line(GetString(role.ToString()), 640, 70.5f);
        var text = head + Line(GetString($"{role}Info").RemoveHtmlTags(), 218, 146f);
        // 名前が長すぎると送れないので、そのときは説明を省く
        return Encoding.UTF8.GetByteCount(text) > 600 ? head : text;
    }

    // 画面内の決まった高さに 1 行を置く。横に入りきらない行は小さくする
    private static string Line(string text, int size, float bottom)
    {
        const float EmAt100 = 5.04f, BaseLine = 416f, MaxWidth = 230f;
        var width = 0f;
        foreach (var c in text) width += c < 0x250 ? 0.6f : 1f;
        if (width * size * EmAt100 / 100f > MaxWidth) size = (int)(MaxWidth * 100f / (width * EmAt100));
        var raise = (BaseLine - bottom) * 100f / (size * EmAt100);
        return System.FormattableString.Invariant($"<size={size}%><voffset={raise:0.##}em>{text}</voffset></size><br>");
    }

    private static void End()
    {
        endTime = 0f;
        // 試合が終わっていても、名前は必ず元に戻す
        foreach (var player in Main.AllPlayerControls)
        {
            if (!IsTarget(player)) continue;
            Send(player, writer =>
            {
                foreach (var other in Main.AllPlayerControls)
                    if (!other.Data.Disconnected) WriteName(writer, other, Main.AllPlayerNames.TryGetValue(other.PlayerId, out var name) ? name : other.Data.PlayerName);
            });
        }
        if (!GameStates.IsInGame) return;
        Utils.SyncAllSettings();
        Utils.NotifyRoles(NoCache: true);
    }

    // 1 人の画面にだけ、まとめて送る
    private static void Send(PlayerControl target, System.Action<MessageWriter> body)
    {
        var writer = MessageWriter.Get(SendOption.Reliable);
        writer.StartMessage(6); // GameDataTo
        writer.Write(AmongUsClient.Instance.GameId);
        writer.WritePacked(target.GetClientId());
        body(writer);
        writer.EndMessage();
        AmongUsClient.Instance.SendOrDisconnect(writer);
        writer.Recycle();
    }

    private static void WriteName(MessageWriter writer, PlayerControl player, string name)
    {
        writer.StartMessage(2); // RPC
        writer.WritePacked(player.NetId);
        writer.Write((byte)RpcCalls.SetName);
        writer.Write(player.Data.NetId);
        writer.Write(name);
        writer.EndMessage();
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
