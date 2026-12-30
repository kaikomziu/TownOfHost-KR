namespace TownOfHost
{
    // [TOH-KR] 入室時とロビーに戻ったときのお知らせ(TownOfHost-Pko 非公式フォークから移植)
    public static class ForkIntro
    {
        // 見出しが 2 行になると本文の 1 行目に重なるので、短くして 1 行に収める
        public static string Title => $"<color={Main.ModColor}>【{Main.ModName}】</color>";

        // 非公式フォークのお知らせは、本文の先頭に小さく入れる
        public static string Notice
            => $"<size=60%><color={Main.ModColor}>This Room Use \"{Main.ModName}\" (Unofficial fork of TownOfHost)</color></size>\n";

        public static void Send(byte sendTo = byte.MaxValue)
        {
            var japanese = Main.ForceJapanese.Value
                || TranslationController.Instance.currentLanguage.languageID == SupportedLangs.Japanese;
            var name = $"<color={Main.ModColor}><b>{Main.ModName}</b></color>";
            var text = japanese
                ? $"これはかるわかが制作したTownOfHostのフォーク版、{name}です。\nバグ報告等は、かるわかに言うか、GitHubのissueからおねがいします。"
                : $"This is {name}, a fork of TownOfHost made by かるわか.\nPlease report bugs to かるわか or via GitHub issues.";
            Utils.SendMessage(Notice + text, sendTo, Title, removeTags: false);
        }
    }
}
