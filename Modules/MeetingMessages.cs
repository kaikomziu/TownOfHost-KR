using System.Collections.Generic;

using TownOfHost.Attributes;
using TownOfHost.Roles.Core;

namespace TownOfHost.Modules;

/// <summary>
/// 会議の最初に届けるメッセージ(Town Of Host-P-P から移植)
/// 役職の OnStartMeeting で <see cref="Enqueue"/> すると本人に届く。
/// 全員に見せる文は <see cref="RoleBase.MeetingAddMessage"/> で返す。
/// </summary>
public static class MeetingMessages
{
    private static readonly List<(byte sendTo, string text, string title)> queue = new();

    // 送る前に消さないこと(救急隊員は会議が始まる前の通報時に積む)
    [GameModuleInitializer]
    public static void Clear() => queue.Clear();

    public static void Enqueue(byte sendTo, string text, string title = "")
    {
        if (text.RemoveHtmlTags() == "") return;
        queue.Add((sendTo, text, title));
    }

    /// <summary>ホストだけが呼ぶ。実際の送信は、チャットの停止が解けてから行われる</summary>
    public static void Send()
    {
        var forAll = new List<string>();
        foreach (var role in CustomRoleManager.AllActiveRoles.Values)
        {
            var text = role.MeetingAddMessage();
            if (text != "") forAll.Add(text);
        }
        if (forAll.Count > 0) Utils.SendMessage(string.Join("\n\n", forAll), removeTags: false);

        foreach (var (sendTo, text, title) in queue)
            Utils.SendMessage(text, sendTo, title, removeTags: false);
        queue.Clear();
    }
}
