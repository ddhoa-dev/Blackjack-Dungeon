using UnityEngine;

[CreateAssetMenu(menuName = "Blackjack/Buffs/Elite Hunter (Gold Bonus)")]
public class Buff_EliteHunter : BuffData
{
    [Header("Vàng nhận thêm (Level 1, 2, 3)")]
    public int[] bonusGold = { 20, 30, 40 };

    public int[] normalGold = { 5, 7, 10 };

    public override string GetDescription(int level)
    {
        int i = Mathf.Clamp(level - 1, 0, bonusGold.Length - 1);
        return $"Hạ địch thường nhận thêm <color=yellow>{normalGold[i]} vàng</color>, hạ Elite nhận thêm <color=yellow>{bonusGold[i]} vàng</color>.";
    }

    public override void OnEnemyKilled(GameManager gm, EnemyData enemyData, int level)
    {
        int[] rewards = gm.eliteEnemiesList.Contains(enemyData) ? bonusGold : normalGold;
        gm.player.AddGold(rewards[Mathf.Clamp(level - 1, 0, rewards.Length - 1)]);
    }
}
