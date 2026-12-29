namespace TownOfHost.Roles.Core.Interfaces;

/// <summary>
/// キルボタンのシングルクリック、ダブルクリックで機能を変えられるようにするためのインターフェース
/// </summary>
public interface IDoubleTrigger
{
    /// <summary>
    /// シングル時のアクションの記述
    /// </summary>
    /// <param name="killer"></param>
    /// <param name="target"></param>
    /// <returns>true:キルする false:キルしない</returns>
    public bool SingleAction(PlayerControl killer, PlayerControl target);
    /// <summary>
    /// ダブル時のアクションの記述
    /// </summary>
    /// <param name="killer"></param>
    /// <param name="target"></param>
    /// <returns>true:キルする false:キルしない</returns>
    public bool DoubleAction(PlayerControl killer, PlayerControl target);
    /// <summary>[TOH-KR] この相手に 2 段階の操作が要るか。false なら 1 回押しで普通にキルする</summary>
    public bool NeedsDoubleTrigger(PlayerControl target) => true;
}
