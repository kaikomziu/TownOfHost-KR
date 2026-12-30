using TownOfHost.Modules.OptionItems;
using TownOfHost.Roles.Core;

namespace TownOfHost.Modules;

/// <summary>
/// [TOH-KR] 6 番目のプリセット「全役職」の初期値。全部の役職を入れて、毎回ランダムに選ぶ遊び向けの設定。
/// 保存された設定を読み込む前に入れるので、部屋主が変えた値はそのまま残る。
/// </summary>
public static class AllRolesPreset
{
    public const int Index = 5;

    public static void Setup()
    {
        // 役職は出現 100%(人数は各役職の初期値)。属性は毎回半分の確率で付く
        foreach (var (role, option) in Options.CustomRoleSpawnChances)
        {
            if (role is CustomRoles.HASFox or CustomRoles.HASTroll) continue;
            option.AllValues[Index] = role >= CustomRoles.NotAssigned ? 5 : 10; // 値は 10% 刻みの番号
        }

        // 役職の決め方はランダム。陣営ごとの人数の幅を決める(番号は RoleAssignManager の設定)
        Set(500, 1);
        Set(511, 1); Set(512, 3);   // インポスター 1〜3(部屋の設定の人数まで)
        Set(521, 0); Set(522, 2);   // マッドメイト 0〜2
        Set(531, 3); Set(532, 15);  // クルー役職 3〜15
        Set(541, 0); Set(542, 3);   // 第三陣営 0〜3
    }

    private static void Set(int id, int value)
    {
        if (OptionItem.FastOptions.TryGetValue(id, out var option)) option.AllValues[Index] = value;
    }
}
