using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] オーバーキラー。キルした相手の死体が増える。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class OverKiller : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(OverKiller),
            player => new OverKiller(player),
            CustomRoles.OverKiller,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            70600,
            SetupOptionItem,
            "ovk"
        );
    public OverKiller(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Count;
    private enum OptionName { OverKillerBodies }
    private static void SetupOptionItem()
    {
        Count = IntegerOptionItem.Create(RoleInfo, 10, OptionName.OverKillerBodies, new(2, 6, 1), 3, false)
            .SetValueFormat(OptionFormat.Pieces);
    }

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        var target = info.AttemptTarget;
        for (var i = 1; i < Count.GetInt(); i++)
        {
            var n = i;
            _ = new LateTask(() =>
            {
                // 本来のキルが防がれた時は何もしない
                if (GameStates.IsMeeting || target.IsAlive()) return;
                Vector2 center = Player.transform.position;
                var angle = n * Mathf.PI * 2f / Count.GetInt();
                target.RpcSnapToForced(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.6f);
                _ = new LateTask(() => { if (!GameStates.IsMeeting) target.RpcMurderPlayer(target); }, 0.2f, "OverKillerBody");
            }, 0.4f * n, "OverKiller");
        }
    }
}
