using UnityEngine;

[CreateAssetMenu(menuName = "Blackjack/Items/Time Clock")]
public class Item_TimeClock : ItemData
{
    public override bool OnUse(GameManager gm)
    {
        if (gm.playerDeck.GetCardsRemaining() < 2) return false;
        gm.UseTimeClockItem();
        return true;
    }
}