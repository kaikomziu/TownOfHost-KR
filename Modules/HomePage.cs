using UnityEngine;

namespace TownOfHost;

/// <summary>[TOH-KR] /hp・/homepage: 公式サイトを開く</summary>
public static class HomePage
{
    private const string Url = "https://kaikomziu.github.io/TownOfHost-KR/";
    public const string Address = "kaikomziu.github.io/TownOfHost-KR/"; // チャットは URL を伏せるので https:// は付けない

    public static string Text => $"公式サイト: {Address}";

    /// <summary>打った本人のパソコンのブラウザで開く</summary>
    public static void Open()
    {
        Application.OpenURL(Url);
        HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, "公式サイトをブラウザで開きました\n" + Address);
    }
}
