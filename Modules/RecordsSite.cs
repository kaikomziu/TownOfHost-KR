using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using TownOfHost.Attributes;

namespace TownOfHost;

/// <summary>
/// [TOH-KR] 称号と戦績を実績サイト(Supabase)へ送る。かるわかの SuperHostRoles+ と同じ形。
/// 初めは送らない。部屋主が「/site on」にした時だけ、フレンドコードのある人の名前と成績を送る。
/// </summary>
public static class RecordsSite
{
    public const string Address = "kaikomziu.github.io/TownOfHost-KR/records.html"; // チャットは URL を伏せるので https:// は付けない
    private const string Url = "https://dopygmihkhdqeybmleao.supabase.co/rest/v1/rpc/";
    private const string Key = "sb_publishable_5JfYsgahF7KMePmShtOk7g_GZ7jtCVe"; // 公開してよいキー。書き込みは合言葉が無いと断られる
    private static readonly string FilePath = Main.DataDirectory + "/records.txt";
    private static readonly object FileLock = new();

    private static Dictionary<string, string> Read()
    {
        var config = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (!File.Exists(FilePath)) return config;
            foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
            {
                var eq = line.IndexOf('=');
                if (eq > 0 && !line.TrimStart().StartsWith("#")) config[line[..eq].Trim()] = line[(eq + 1)..].Trim();
            }
        }
        catch (Exception ex) { Logger.Exception(ex, "RecordsSite"); }
        return config;
    }

    private static void Write(bool enabled, string secret)
    {
        lock (FileLock)
        {
            Directory.CreateDirectory(Main.DataDirectory);
            File.WriteAllText(FilePath,
                "# 実績サイトの設定。Enabled=on で、試合の後に成績を送る\r\n"
                + "# Secret はこの部屋の合言葉。人に見せないでください\r\n"
                + $"Enabled={(enabled ? "on" : "off")}\r\nSecret={secret}\r\n", new UTF8Encoding(false));
        }
    }

    public static bool Enabled => Read().TryGetValue("Enabled", out var value) && value.Equals("on", StringComparison.OrdinalIgnoreCase);

    public static void SetEnabled(bool enabled)
    {
        var config = Read();
        var secret = config.TryGetValue("Secret", out var value) && value.Length >= 32
            ? value
            : Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        try { Write(enabled, secret); }
        catch (Exception ex) { Logger.Exception(ex, "RecordsSite"); }
    }

    [PluginModuleInitializer]
    public static void CreateIfNotExists()
    {
        try { if (!File.Exists(FilePath)) SetEnabled(false); }
        catch (Exception ex) { Logger.Exception(ex, "RecordsSite"); }
    }

    private static string Json(string value)
    {
        var sb = new StringBuilder("\"");
        foreach (var c in value ?? "")
        {
            if (c is '"' or '\\') sb.Append('\\').Append(c);
            else if (c < ' ') sb.Append(' ');
            else sb.Append(c);
        }
        return sb.Append('"').ToString();
    }

    /// <summary>1 人分の JSON を組み立てる</summary>
    public static string Row(string code, string name, params (string key, int value)[] numbers)
    {
        var sb = new StringBuilder($"{{\"code\":{Json(code)},\"name\":{Json(name)}");
        foreach (var (key, value) in numbers) sb.Append($",\"{key}\":{value}");
        return sb.Append('}').ToString();
    }

    /// <summary>試合の後に送る(ゲームを止めないように裏で送る)</summary>
    public static void Upload(List<string> rows, string roomName)
    {
        if (rows.Count == 0 || !Enabled) return;
        if (!Read().TryGetValue("Secret", out var secret) || secret.Length < 32) return;
        var register = $"{{\"p_secret\":{Json(secret)},\"p_name\":{Json(roomName)}}}";
        var upsert = $"{{\"p_secret\":{Json(secret)},\"p_records\":[{string.Join(",", rows)}]}}";
        _ = Task.Run(async () =>
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                http.DefaultRequestHeaders.Add("apikey", Key);
                foreach (var (function, body) in new[] { ("toh_register", register), ("toh_upsert", upsert) })
                {
                    using var content = new StringContent(body, Encoding.UTF8, "application/json");
                    using var response = await http.PostAsync(Url + function, content);
                    Logger.Info($"実績サイトへ送信 {function}: {(int)response.StatusCode}", "RecordsSite");
                }
            }
            catch (Exception ex) { Logger.Error($"実績サイトへの送信に失敗: {ex.Message}", "RecordsSite"); }
        });
    }
}
