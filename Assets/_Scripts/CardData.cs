using UnityEngine;

// Dòng này giúp bạn tạo lá bài bằng chuột phải trong Unity
[CreateAssetMenu(fileName = "New Card", menuName = "Blackjack/Card")]
public class CardData : ScriptableObject
{
    // Only runtime copies receive these fields. The instance identifies the physical card.
    internal int Rank { get; set; }
    internal CardSuit Suit { get; private set; }
    private CardTier grade;
    internal int Tier => (int)grade;
    internal string Title => (Rank switch {1=>"A",11=>"J",12=>"Q",13=>"K",_=>Rank.ToString()})+" "+ForgeConfig.Suits[(int)Suit];
    internal void SetFace(ForgeConfig config,CardSuit suit,int tier)
    {
        Suit=suit;
        grade=(CardTier)tier;
        name=config.originals[(int)suit*13+Rank-1].name;
        cardImage=config.Face(Rank,suit,tier);
    }
    public string cardName; // Ví dụ: "Ace of Spades"
    public int value;       // Giá trị: 1 đến 11 (J,Q,K là 10, A là 11)
    public Sprite cardImage; // Hình ảnh hiển thị
}