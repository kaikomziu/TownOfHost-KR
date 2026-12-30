using System.Linq;
using Hazel;

namespace TownOfHost.Modules;

/// <summary>
/// [TOH-KR] MOD を入れていない人が打った能力コマンドを、空白の発言を続けて送って画面の外へ押し流す。
/// チャットに残る発言の数には上限があるので、上限ぶん送ると元の発言は消える。
/// 同じやり方は Endless Host Roles などにある(コードは新しく作ったもの)。
/// </summary>
public static class CommandHider
{
    private static readonly string[] Commands = { "/bt", "/sh", "/sw", "/swap", "/bl", "/balance", "/babel" };
    private const int Count = 20;   // ゲームがチャットに残す発言の数
    private const int PerPacket = 10;
    private static readonly string Blank = new string('\n', 30) + "　";

    public static void HideIfNeeded(PlayerControl speaker, string text)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInGame || speaker == null || speaker.AmOwner) return;
        if (!Options.HideAbilityCommands.GetBool()) return;
        var word = text.Split(' ', '　')[0].ToLowerInvariant();
        if (!Commands.Contains(word)) return;

        // 死んでいる人の発言は生きている人に見えないので、生きている人から送る
        var sender = Main.AllAlivePlayerControls.OrderBy(p => p.PlayerId).FirstOrDefault();
        if (sender == null) return;
        var name = sender.Data.PlayerName;

        sender.SetName("　");
        for (var i = 0; i < Count; i++) HudManager.Instance.Chat.AddChat(sender, Blank);
        sender.SetName(name);

        for (var sent = 0; sent < Count; sent += PerPacket)
        {
            var writer = CustomRpcSender.Create("CommandHider", SendOption.Reliable);
            writer.StartMessage(-1);
            writer.StartRpc(sender.NetId, (byte)RpcCalls.SetName).Write(sender.Data.NetId).Write("　").EndRpc();
            for (var i = 0; i < PerPacket; i++)
                writer.StartRpc(sender.NetId, (byte)RpcCalls.SendChat).Write(Blank).EndRpc();
            writer.StartRpc(sender.NetId, (byte)RpcCalls.SetName).Write(sender.Data.NetId).Write(name).EndRpc();
            writer.EndMessage();
            writer.SendMessage();
        }
    }
}
