using UnityEngine;

public enum CardSuit { Heart, Diamond, Club, Spade }
public enum CardTier { Normal, Bronze, Silver, Gold }

[CreateAssetMenu(menuName="Blackjack/Forge")]
public sealed class ForgeConfig : ScriptableObject
{
    [System.Serializable]
    public struct Tier
    {
        [Min(1)] public int points;
        [Min(0)] public int price, conversion, heal, healPercent, gold, block, attack;
    }

    [Min(1)] public int points = 4;
    [Range(1,2)] public int conversions = 2;
    [Min(1)] public int copies = 3;
    [Range(12,52)] public int minCards = 32;
    [Min(0)] public int destroyBase = 40, destroyStep = 5, destroyLimit = 65;
    [Min(1)] public int stepEvery = 3;
    [Min(0)] public int goldLimit = 40;
    [Min(0)] public int diamondBronzeRefund = 5;
    [Range(0,100)] public int blockLimit = 60;
    public Tier normal, bronze, silver, gold;
    [HideInInspector] public CardData[] originals;
    [HideInInspector] public Sprite[] faces;

    internal Tier At(int tier) => tier switch { 1=>bronze, 2=>silver, 3=>gold, _=>normal };
    internal int DestroyPrice(int count) => Mathf.Min(destroyLimit,destroyBase+count/Mathf.Max(1,stepEvery)*destroyStep);
    internal Sprite Face(int rank,CardSuit suit,int tier) => faces[((int)suit*13+rank-1)*4+tier];
    internal static readonly string[] Suits = {"Cơ","Rô","Chuồn","Bích"};
    internal static readonly string[] Metals = {"Thường","Đồng","Bạc","Vàng"};
    internal string Effect(CardSuit suit,int tier)
    {
        if (tier==0) return "Chưa cường hóa";
        Tier t=At(tier);
        return suit switch {
            CardSuit.Heart => $"Thắng: hồi {t.heal} HP + {t.healPercent}% cược",
            CardSuit.Diamond => $"+{t.gold}g kể cả hòa và thua",
            CardSuit.Club => $"Thua: giảm {t.block}% sát thương cược",
            _ => $"Thắng: +{t.attack}% sát thương"
        };
    }
}
