using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TownOfHost.Attributes;

namespace TownOfHost;

/// <summary>
/// [TOH-KR] 「/discord」で部屋主の Discord を表示する。
/// 中身は TOHKR_DATA/discord.txt で変えられる(使うたびに読み直すので、再起動はいらない)。
/// チャットで消されないように、https:// と http:// は取り除いて送る。
/// </summary>
public static class DiscordLink
{
    public const string Title = "<b><color=#5865F2>【Discord】</color></b>";

    private static readonly string FilePath = Main.DataDirectory + "/discord.txt";
    private const string DefaultContent =
        "# /discord で表示する内容を、この下の行に書いて保存してください(# で始まる行は表示されません)\r\n"
        + "# https:// は付けないでください。例: discord.gg/xxxxxxx\r\n";

    [PluginModuleInitializer]
    public static void CreateIfNotExists()
    {
        try
        {
            if (File.Exists(FilePath)) return;
            Directory.CreateDirectory(Main.DataDirectory);
            File.WriteAllText(FilePath, DefaultContent);
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "DiscordLink");
        }
    }

    public static string Text()
    {
        try
        {
            CreateIfNotExists();
            var lines = File.ReadAllLines(FilePath).Where(line => !line.TrimStart().StartsWith("#"));
            var text = Regex.Replace(string.Join("\n", lines), "https?://", "", RegexOptions.IgnoreCase).Trim();
            if (text != "") return text;
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "DiscordLink");
        }
        return "Discord はまだ設定されていません";
    }
}
