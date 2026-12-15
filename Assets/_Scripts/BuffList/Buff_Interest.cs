using UnityEngine;

[CreateAssetMenu(menuName = "Blackjack/Buffs/Interest")]
public sealed class Buff_Interest : BuffData
{
    [Min(1)] public int goldPerStep = 25;
    [Min(1)] public int maxSteps = 7;
    public Vector3Int rates = new Vector3Int(1, 2, 3);

    private int Rate(int level) => level <= 1 ? rates.x : level == 2 ? rates.y : rates.z;

    public int Interest(int gold, int level)
    {
        int steps = Mathf.Clamp(gold / Mathf.Max(1, goldPerStep), 0, maxSteps);
        return steps * Rate(level);
    }

    public override string GetDescription(int level) =>
        $"Cuối màn, mỗi <color=yellow>{goldPerStep}g</color> đang có sinh <color=yellow>{Rate(level)}g</color> lãi (tối đa {maxSteps * Rate(level)}g). Tính sau Rô, trước thưởng hạ địch.";
}
