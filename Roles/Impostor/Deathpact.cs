using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] デスパクト。変身の画面で選んだ人たちは、時間内に全員で集まらないと死ぬ。会議が始まると取り消しになる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Deathpact : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Deathpact),
            player => new Deathpact(player),
            CustomRoles.Deathpact,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            72800,
            SetupOptionItem,
            "dpc"
        );
    public Deathpact(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private static OptionItem Members;
    private enum OptionName { DeathpactDuration, DeathpactMembers }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.DeathpactDuration, new(10f, 90f, 5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Members = IntegerOptionItem.Create(RoleInfo, 12, OptionName.DeathpactMembers, new(2, 4, 1), 2, false)
            .SetValueFormat(OptionFormat.Players);
    }

    private const float GatherRange = 1.5f;
    private static readonly HashSet<Deathpact> instances = new();
    [TownOfHost.Attributes.GameModuleInitializer]
    public static void InitInstances() => instances.Clear(); // 途中で部屋を抜けた試合の残りを消す
    private readonly List<byte> pact = new();
    private bool active;
    private float deadline, readyAt;
    private int shownSeconds;

    public override void Add()
    {
        instances.Add(this);
        CustomRoleManager.LowerOthers.Add(LowerForMembers);
    }
    public override void OnDestroy() => instances.Remove(this);

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.ShapeshifterCooldown = 1f; // 何人か選ぶので短くする。次の契約までの待ち時間は自分で数える
        AURoleOptions.ShapeshifterDuration = 1f;
    }

    public override bool OnCheckShapeshift(PlayerControl target, ref bool animate)
    {
        animate = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive()) return false;
        if (active || Time.time < readyAt || target.PlayerId == Player.PlayerId || !target.IsAlive()) return false;
        if (pact.Contains(target.PlayerId)) return false;
        pact.Add(target.PlayerId);
        if (pact.Count >= Members.GetInt())
        {
            active = true;
            deadline = Time.time + Duration.GetFloat();
            shownSeconds = -1;
        }
        SendRPC();
        Player.RpcResetAbilityCooldown();
        Utils.NotifyRoles();
        return false;
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask || !active) return;
        var members = pact.Select(Utils.GetPlayerById).Where(p => p != null).ToArray();
        // 誰かが先に死んだ・抜けた場合と、全員が集まった場合は解除
        if (members.Length < pact.Count || members.Any(p => !p.IsAlive()) || Gathered(members))
        {
            End();
            return;
        }
        var left = Mathf.CeilToInt(deadline - Time.time);
        if (left <= 0)
        {
            foreach (var member in members) SnrTools.Kill(Player, member, CustomDeathReason.Deathpact);
            End();
            return;
        }
        if (left == shownSeconds) return;
        shownSeconds = left;
        SendRPC();
        foreach (var member in members) Utils.NotifyRoles(SpecifySeer: member);
    }
    private static bool Gathered(PlayerControl[] members)
        => members.All(a => members.All(b => Vector2.Distance(a.GetTruePosition(), b.GetTruePosition()) <= GatherRange));
    private void End()
    {
        pact.Clear();
        active = false;
        readyAt = Time.time + Cooldown.GetFloat();
        SendRPC();
        if (!GameStates.IsMeeting) Utils.NotifyRoles();
    }
    public override void OnStartMeeting()
    {
        if (pact.Count > 0) End();
    }
    public override void AfterMeetingTasks() => readyAt = Time.time + Cooldown.GetFloat();

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(active);
        sender.Writer.Write(shownSeconds);
        sender.Writer.Write((byte)pact.Count);
        foreach (var id in pact) sender.Writer.Write(id);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        active = reader.ReadBoolean();
        shownSeconds = reader.ReadInt32();
        pact.Clear();
        var count = reader.ReadByte();
        for (var i = 0; i < count; i++) pact.Add(reader.ReadByte());
    }

    /// <summary>契約させられた人の画面に、残り時間と相手の方向を出す</summary>
    private static string LowerForMembers(PlayerControl seer, PlayerControl seen, bool isForMeeting, bool isForHud)
    {
        seen ??= seer;
        if (isForMeeting || seer.PlayerId != seen.PlayerId || !seer.IsAlive()) return "";
        foreach (var role in instances)
        {
            if (!role.active || !role.pact.Contains(seer.PlayerId)) continue;
            var others = role.pact.Where(id => id != seer.PlayerId).Select(Utils.GetPlayerById).Where(p => p != null)
                .Select(p => $"{ForkUtils.GetPlayerColor(p.PlayerId)}{RoleTools.Arrow(seer.GetTruePosition(), p.GetTruePosition())}");
            var left = Mathf.Max(0, role.shownSeconds);
            return Utils.ColorString(Palette.ImpostorRed, string.Format(GetString("DeathpactGather"), left)) + " " + string.Join(" ", others);
        }
        return "";
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && !isForMeeting && pact.Contains(seen.PlayerId) ? Utils.ColorString(Palette.ImpostorRed, "◀") : "";
    }
    public override string GetAbilityButtonText() => GetString("DeathpactButton");
}
