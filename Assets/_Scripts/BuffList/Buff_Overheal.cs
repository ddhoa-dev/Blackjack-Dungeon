using UnityEngine;

[CreateAssetMenu(menuName="Blackjack/Buffs/Overheal")]
public sealed class Buff_Overheal : BuffData
{
    internal static int Capacity(int level) => 150 + level * 100;
    private static int Rate(int level) => level == 1 ? 4 : level == 2 ? 6 : 9;

    // Stored in tenths of one HP so repeated small heals keep their fractional credit.
    internal static int Damage(int tenths, int level, int enemyMax) =>
        (int)System.Math.Round((double)enemyMax * tenths * Rate(level) / 100000d);

    public override string GetDescription(int level) =>
        $"Tích toàn bộ HP dư và {level*10}% HP hồi, tối đa {Capacity(level)}. Thắng tiêu tối đa bằng cược. Mỗi 10 HP gây 0,{Rate(level)}% HP tối đa địch. Chỉ một bình máu nạp mỗi màn.";
}
