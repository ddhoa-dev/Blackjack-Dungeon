using UnityEngine;

[CreateAssetMenu(menuName = "Blackjack/Items/Health Potion")]
public class Item_HealthPotion : ItemData
{
    public int healAmount = 100;

    public override bool OnUse(GameManager gm)
    {
        return gm.player.Heal(healAmount, true);
    }
}