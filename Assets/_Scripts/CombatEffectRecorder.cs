using System.Collections.Generic;
using UnityEngine;

internal readonly struct CombatEffectStep
{
    internal readonly string Title;
    internal readonly Sprite Icon;
    internal readonly int Before, After, Level;
    internal readonly BuffData Buff;
    internal readonly CardSuit? Suit;
    internal readonly bool Enemy;
    internal CombatEffectStep(string title, Sprite icon, int before, int after, BuffData buff, bool enemy, int level, CardSuit? suit)
    {
        Suit = suit;
        Title = title;
        Icon = icon;
        Before = before;
        After = after;
        Buff = buff;
        Level = level;
        Enemy = enemy;
    }
}

// A snapshot of the actual arithmetic. Playback never calls a gameplay hook.
internal sealed class CombatEffectRecorder
{
    internal readonly List<CombatEffectStep> Steps = new List<CombatEffectStep>();
    internal void Record(int before, int after, string title, Sprite icon = null, BuffData buff = null, bool enemy = false, int level = 0, CardSuit? suit = null)
    {
        if (before != after) Steps.Add(new CombatEffectStep(title, icon, before, after, buff, enemy, level, suit));
    }

    internal void Record(int before, int after, RuntimeBuff source)
    {
        if (before == after) return;
        Record(before,after,source.data.buffName,source.data.icon,source.data,level:source.level);
    }
}

// Keep cumulative factors so the displayed deltas sum to the single rounded result.
internal sealed class RoundModifiers
{
    private readonly List<(float factor, ItemData item, RuntimeBuff buff)> multipliers = new List<(float, ItemData, RuntimeBuff)>();
    internal ItemData Shield;
    internal double BerserkerFactor { get; private set; } = 1d;
    internal bool BetLocked { get; private set; }

    internal void LockBet(CharacterBase player)
    {
        var buff = player.activeBuffs.Find(b => b.data is Buff_Berserker);
        BerserkerFactor = buff == null ? 1d : Buff_Berserker.Factor(player, buff.level);
        BetLocked = true;
    }
    internal void Clear()
    {
        multipliers.Clear();
        Shield = null;
        BetLocked = false;
        BerserkerFactor = 1d;
    }

    internal void Add(float cumulative, ItemData item, RuntimeBuff buff) => multipliers.Add((cumulative,item,buff));

    internal int Apply(int damage, float factor, CombatEffectRecorder log)
    {
        if (factor <= 1f) return damage;
        int final = Mathf.RoundToInt(damage * factor);
        int previous = damage;
        foreach (var source in multipliers)
        {
            int next = Mathf.RoundToInt(damage * source.factor);
            if (source.buff != null) log.Record(previous,next,source.buff);
            else log.Record(previous,next,source.item ? source.item.itemName : "Tăng sát thương",
                source.item ? source.item.icon : null);
            previous = next;
        }
        log.Record(previous,final,"Hệ số sát thương");
        return final;
    }
}
