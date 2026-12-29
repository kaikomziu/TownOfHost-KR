namespace TownOfHost
{
    // [TOH-KR] 入室時とロビーに戻ったときのお知らせ(TownOfHost-Pko 非公式フォークから移植)
    public static class ForkIntro
    {
        public static string Title
            => $"<color={Main.ModColor}>【This Room Use \"{Main.ModName}\" (Unofficial fork of TownOfHost)】</color>";

        public static void Send(byte sendTo = byte.MaxValue)
        {
            var japanese = Main.ForceJapanese.Value
                || TranslationController.Instance.currentLanguage.languageID == SupportedLangs.Japanese;
            var name = $"<color={Main.ModColor}><b>{Main.ModName}</b></color>";
            var text = japanese
                ? $"これはかるわかが制作したTownOfHostのフォーク版、{name}です。\nバグ報告等は、かるわかに言うか、GitHubのissueからおねがいします。"
                : $"This is {name}, a fork of TownOfHost made by かるわか.\nPlease report bugs to かるわか or via GitHub issues.";
            Utils.SendMessage(text, sendTo, Title, removeTags: false);
        }
    }
}
