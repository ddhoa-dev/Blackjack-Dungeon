using UnityEngine;

[CreateAssetMenu(menuName="Blackjack/Buffs/Thorns")]
public sealed class Buff_Thorns : BuffData
{
    private static int Rate(int level) => level == 1 ? 5 : level == 2 ? 8 : 12;
    private static int Cap(int level) => 250 + 50 * level;

    public override string GetDescription(int level)
    {
        int rate = Rate(level);
        return $"Khi thua và còn sống, mỗi 10 sát thương cược đã chặn phản {rate/10},{rate%10}% HP tối đa của địch. Tối đa {Cap(level)*rate/100}% mỗi ván.";
    }

    internal static int Reflect(int blocked, int level, int maxHP) =>
        (int)System.Math.Round((double)maxHP * Mathf.Clamp(blocked, 0, Cap(level)) * Rate(level) / 10000d);
}
