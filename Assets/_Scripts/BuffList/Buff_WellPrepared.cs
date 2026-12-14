using UnityEngine;

[CreateAssetMenu(fileName = "New Buff_WellPrepared", menuName = "Blackjack/Buffs/WellPrepared")]
public class Buff_WellPrepared : BuffData
{
    public float[] healPercentages = { 0.1f, 0.2f, 0.4f };

    public override string GetDescription(int level)
    {
        int index = Mathf.Clamp(level - 1, 0, healPercentages.Length - 1);
        int percent = Mathf.RoundToInt(healPercentages[index] * 100);
        return $"Hồi <color=green>{percent}%</color> máu tối đa khi vào ải Elite.";
    }

    public override void OnLevelStart(GameManager gm, int level)
    {
        if (!LevelManager.IsEliteLevel(gm.currentLevel)) return;
        int index = Mathf.Clamp(level - 1, 0, healPercentages.Length - 1);
        gm.player.Heal(Mathf.RoundToInt(gm.player.maxHP * healPercentages[index]));
    }
}
