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
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] サイコメトリスト。死体の近くでベントを使うと、死因・経過時間・キラーが逃げた方向がわかる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Psychometrist : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Psychometrist),
            player => new Psychometrist(player),
            CustomRoles.Psychometrist,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            65600,
            SetupOptionItem,
            "psm",
            "#c78bd6"
        );
    public Psychometrist(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private readonly Dictionary<byte, (float time, string arrow)> records = new();

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    private string note = "";
    private int noteId;
    private void Show(string text, float seconds = 8f)
    {
        note = text;
        SendNote();
        Utils.NotifyRoles(SpecifySeer: Player);
        var current = ++noteId;
        _ = new LateTask(() =>
        {
            if (current != noteId) return;
            note = "";
            SendNote();
            Utils.NotifyRoles(SpecifySeer: Player);
        }, seconds, "RoleNote");
    }
    private void SendNote()
    {
        using var sender = CreateSender();
        sender.Writer.Write(note);
    }
    public override void ReceiveRPC(MessageReader reader) => note = reader.ReadString();
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return !isForMeeting && Is(seer) && Is(seen) && note != "" ? $"\n<color=#ffffff>{note}</color>" : "";
    }
    public override void Add() => CustomRoleManager.OnMurderPlayerOthers.Add(Record);
    public override void OnDestroy() => CustomRoleManager.OnMurderPlayerOthers.Remove(Record);
    private void Record(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        var (killer, target) = info.AttemptTuple;
        var id = target.PlayerId;
        Vector2 body = target.transform.position;
        var time = Time.time;
        records[id] = (time, "・");
        if (info.IsSuicide) return;
        // 少し後のキラーの位置から、逃げた方向を覚える
        _ = new LateTask(() =>
        {
            if (killer != null) records[id] = (time, RoleTools.Arrow(body, killer.transform.position));
        }, 3f, "Psychometrist");
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return false;
        Vector2 me = Player.transform.position;
        var found = Object.FindObjectsOfType<DeadBody>()
            .Where(b => records.ContainsKey(b.ParentId) && Vector2.Distance(me, b.TruePosition) <= 3f)
            .OrderBy(b => Vector2.Distance(me, b.TruePosition)).FirstOrDefault();
        if (found == null) { Show(GetString("PsychometristNone"), 4f); return false; }
        var (time, arrow) = records[found.ParentId];
        var reason = GetString($"DeathReason.{PlayerState.GetByPlayerId(found.ParentId).DeathReason}");
        Show(string.Format(GetString("PsychometristResult"), reason, (int)(Time.time - time), arrow), 10f);
        return false;
    }
}
