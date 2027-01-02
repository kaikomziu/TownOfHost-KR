namespace TownOfHost.Modules;

/// <summary>[TOH-KR] TOH 系・SuperNewRoles(SHR)系で使うコマンド名を、同じ働きのコマンドに読み替える</summary>
public static class CommandAlias
{
    public static string[] Normalize(string[] args)
    {
        if (args.Length == 0) return args;
        switch (args[0])
        {
            case "/tp" when args.Length > 1 && args[1] is "i" or "o":
                return new[] { args[1] == "i" ? "/tpin" : "/tpout" };
            case "/w":
            case "/winners":
                return Replace(args, "/win");
            case "/haison":
            case "/廃村":
            case "/fe":
            case "/forceend":
                return Replace(args, "/end");
            // /mt は会議を始めることもあるので、会議中だけ読み替える
            case "/endmeeting":
            case "/meetingend":
            case "/会議終了":
                return GameStates.IsMeeting ? Replace(args, "/mt") : args;
            case "/hr":
                var rest = new string[args.Length + 1];
                (rest[0], rest[1]) = ("/h", "r");
                System.Array.Copy(args, 1, rest, 2, args.Length - 1);
                return rest;
            case "/ach":
            case "/achievement":
            case "/achievements":
                return Replace(args, "/title");
            default:
                return args;
        }
    }
    private static string[] Replace(string[] args, string command)
    {
        var result = (string[])args.Clone();
        result[0] = command;
        return result;
    }
}
