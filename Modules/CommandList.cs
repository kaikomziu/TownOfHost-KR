using System.Text;

namespace TownOfHost
{
    // [TOH-KR] 「/cmd」で表示するコマンド一覧(TownOfHost-Pko 非公式フォークの方式を移植)
    // ※ChatCommandPatch.cs のコマンドを追加・変更・削除したら、ここも直すこと
    public static class CommandList
    {
        public const string Title = "<b><color=#ff8c00>【コマンド一覧】</color></b>";

        // 見出しと中身の色(明るい吹き出しでも読める濃さ)
        private const string EveryoneColor = "#1a8cff";
        private const string HostColor = "#d96a00";

        private static void Header(StringBuilder sb, string color, string text)
            => sb.Append($"<b><color={color}>--{text}--</color></b>\n");
        private static void Line(StringBuilder sb, string color, string command, string desc)
            => sb.Append($"<color={color}>{command}</color> {desc}\n");

        public static string ForEveryone()
        {
            var sb = new StringBuilder("<size=70%>");
            Header(sb, EveryoneColor, "誰でも");
            Line(sb, EveryoneColor, "/n", "今の設定");
            Line(sb, EveryoneColor, "/n r", "役職一覧");
            Line(sb, EveryoneColor, "/h n", "設定の説明");
            Line(sb, EveryoneColor, "/m", "自分の役職(試合中)");
            Line(sb, EveryoneColor, "/l", "前回の試合結果");
            Line(sb, EveryoneColor, "/kl", "キルログ");
            Line(sb, EveryoneColor, "/t 名前", "テンプレート表示");
            Line(sb, EveryoneColor, "/bt 色かID 役職", "役職を当てる(ゲッサー・会議中)");
            Line(sb, EveryoneColor, "/bl ID ID", "2 人を天秤にかける(天秤・会議中)");
            Line(sb, EveryoneColor, "/sw ID ID", "票を入れ替える(スワッパー・会議中)");
            Line(sb, EveryoneColor, "/sh 色かID", "撃つ(会議シェリフ・会議中)");
            Line(sb, EveryoneColor, "/babel 番号", "話し方の掟(バベル・会議中)");
            Line(sb, EveryoneColor, "/kf", "画面の暗転を直す(部屋主が打つと全員)");
            Line(sb, EveryoneColor, "/discord", "部屋主の Discord");
            Line(sb, EveryoneColor, "/cmd", "この一覧");
            return sb.ToString();
        }

        // 1 つのメッセージが長くなりすぎないように、追加分は分けて送る
        public static string Extra()
        {
            var sb = new StringBuilder("<size=70%>");
            Header(sb, EveryoneColor, "誰でも(その2)");
            Line(sb, EveryoneColor, "/id", "全員の ID・色・名前");
            Line(sb, EveryoneColor, "/title", "称号と戦績(/title ID でほかの人)");
            Line(sb, EveryoneColor, "/mod", "モデレーターができること");
            Line(sb, EveryoneColor, "/hp", "公式サイト(/homepage)");
            Line(sb, EveryoneColor, "/site", "実績サイトの場所");
            Line(sb, EveryoneColor, "/death", "自分の死因(死んだ後)");
            Line(sb, EveryoneColor, "/color 色", "色を変える(ロビー)");
            Line(sb, EveryoneColor, "/name 名前", "名前を変える(ロビー・許可制)");
            Line(sb, EveryoneColor, "/tpin /tpout", "船の中と外へ(ロビー。/tp i・/tp o も可)");
            Line(sb, EveryoneColor, "/dice", "サイコロを振る");
            return sb.ToString();
        }

        public static string ForHostExtra()
        {
            var sb = new StringBuilder("<size=70%>");
            Header(sb, HostColor, "部屋主専用(その2)");
            Line(sb, HostColor, "/end", "廃村");
            Line(sb, HostColor, "/mt", "会議を始める・終わらせる");
            Line(sb, HostColor, "/kick ID", "追い出す");
            Line(sb, HostColor, "/ban ID", "BAN する");
            Line(sb, HostColor, "/site on・off", "成績をサイトに送る");
            Line(sb, HostColor, "/mod add・del ID", "モデレーターの任命");
            Line(sb, HostColor, "/ai on・off・undo", "AI との接続(ロビー)");
            Line(sb, HostColor, "/rule", "部屋のルールを全員に表示");
            Line(sb, HostColor, "/name on・off", "/name を許可する");
            return sb.ToString();
        }

        public static string ForHost()
        {
            var sb = new StringBuilder("<size=70%>");
            Header(sb, HostColor, "部屋主専用");
            Line(sb, HostColor, "/h", "ヘルプ");
            Line(sb, HostColor, "/h r 役職名", "役職の説明");
            Line(sb, HostColor, "/h a limp", "属性の説明");
            Line(sb, HostColor, "/h m モード名", "モードの説明");
            Line(sb, HostColor, "/say 文", "全員に伝言");
            Line(sb, HostColor, "/win", "前回の勝者");
            Line(sb, HostColor, "/dis crewmate・impostor", "切断扱いで終了");
            Line(sb, HostColor, "/exile ID", "追放");
            Line(sb, HostColor, "/kill ID", "キル");
            Line(sb, HostColor, "/r 名前", "名前変更");
            Line(sb, HostColor, "/hn 名前", "配信用の伏せ名");
            Line(sb, HostColor, "/mw 秒", "メッセージの間隔");
            Line(sb, HostColor, "/v", "全員のMODバージョン");
            Line(sb, HostColor, "/dump", "ログを書き出す");
            return sb.ToString();
        }
    }
}
