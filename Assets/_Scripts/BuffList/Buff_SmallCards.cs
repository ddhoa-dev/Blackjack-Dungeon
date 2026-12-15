using UnityEngine;

[CreateAssetMenu(menuName = "Blackjack/Buffs/Small Cards")]
public sealed class Buff_SmallCards : BuffData
{
    internal static int PercentPerCard(int level) => level <= 1 ? 30 : level == 2 ? 45 : 60;
    internal static bool Qualifies(CardData card) => card != null && card.value >= 2 && card.value <= 6;

    public override string GetDescription(int level) =>
        $"Khi thắng, mỗi lá từ 2 đến 6 trên tay bạn tăng {PercentPerCard(level)}% sát thương. Cộng dồn không giới hạn.";

    public override int ModifyPlayerDamage(int finalDamage, GameManager gm, int level)
    {
        int count = 0;
        foreach (var card in gm.playerHand)
            if (Qualifies(card)) count++;

        double bonus = System.Math.Round((double)finalDamage * count * PercentPerCard(level) / 100);
        return (int)System.Math.Min(int.MaxValue, finalDamage + bonus);
    }
}
