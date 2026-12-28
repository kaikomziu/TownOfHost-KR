namespace TownOfHost.Roles.Core.Interfaces;

/// <summary>
/// ファントムの「消える」ボタンを、透明化ではなく「押すと能力が出るボタン」として使う役職
/// (TownOfHost-Pko のフォーク版 Town Of Host-P-P から、使う分だけ移植)
/// </summary>
public interface IUsePhantomButton
{
    /// <summary>ボタンが押されたときの処理(ホストのみ)</summary>
    /// <param name="AdjustKillCooldown">true なら、キルクールの残りを保つ調整をする</param>
    /// <param name="ResetCooldown">true で能力ボタンのクールダウンを入れ直す。false は入れない。null はボタンの戻し処理もしない</param>
    void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown);

    /// <summary>押した後にファントムへ戻すかどうか(false ならボタンが消える)</summary>
    bool IsPhantomRole => true;
}
