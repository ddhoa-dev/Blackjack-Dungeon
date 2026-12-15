using UnityEngine;

[CreateAssetMenu(menuName="Blackjack/Buffs/Berserker")]
public sealed class Buff_Berserker : BuffData
{
    internal static int PercentPerPoint(int level) => level == 1 ? 4 : level == 2 ? 7 : 10;

    public override string GetDescription(int level) =>
        $"Khi nhấn COMBAT, mỗi 1% HP dưới mốc 60% tăng {PercentPerPoint(level)}% sát thương nếu thắng. Tối đa +{50 * PercentPerPoint(level)}% khi còn 10% HP hoặc ít hơn.";

    internal static double Factor(CharacterBase player, int level)
    {
        int max = player.maxHP;
        if (max <= 0) return 1;
        double deficit = 60d - 100d * player.CurrentHP / max;
        return 1d + System.Math.Min(50d, System.Math.Max(0d, deficit)) * PercentPerPoint(level) / 100d;
    }

    public override int ModifyPlayerDamage(int finalDamage, GameManager gm, int level) =>
        (int)System.Math.Min(int.MaxValue, System.Math.Round(finalDamage * gm.Modifiers.BerserkerFactor));
}
