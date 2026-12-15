using System.Collections.Generic;
using UnityEngine;

public class DeckManager : MonoBehaviour
{
    [Header("Dữ liệu Bài")]
    public List<CardData> deckPattern; // Bộ bài gốc (Template)

    [Header("Trạng thái Runtime")]
    // Để public để nhìn trên Inspector cho dễ debug, sau này đổi về private
    public List<CardData> drawPile = new List<CardData>();
    public List<CardData> discardPile = new List<CardData>();

    internal ForgeConfig Forge { get; private set; }
    internal int Removed { get; private set; }
    internal int GoldThisLevel;
    private List<CardData> run;
    internal List<CardData> Cards => run ?? deckPattern;

    internal void BeginRun(ForgeConfig config)
    {
        if(!config || config.originals?.Length!=52 || config.faces?.Length!=208 ||
           System.Array.Exists(config.faces,s=>!s) ||
           deckPattern.Exists(c=>!c || System.Array.IndexOf(config.originals,c)<0))
        {
            Debug.LogError("Forge: thiếu dữ liệu mặt bài");
            return;
        }
        Release();
        Forge=config;
        Removed=GoldThisLevel=0;
        run=new List<CardData>();
        foreach(var source in deckPattern)
        {
            int index=System.Array.IndexOf(config.originals,source);
            var card=Instantiate(source);
            card.Rank=index%13+1;
            card.SetFace(config,(CardSuit)(index/13),0);
            run.Add(card);
        }
    }

    internal void RemoveCard(CardData card)
    {
        if(!run.Remove(card)) return;
        drawPile.Remove(card);
        discardPile.Remove(card);
        Removed++;
        Destroy(card);
    }

    void Release()
    {
        if(run!=null) foreach(var c in run) if(c) Destroy(c);
        run=null;
    }

    void OnDestroy() => Release();

    // Rebuild piles from the current run, including forged cards.
    public void InitializeDeck()
    {
        drawPile.Clear();
        discardPile.Clear();
        drawPile.AddRange(Cards);
        ShuffleDeck(drawPile);
    }

    // Hàm xào bài (Dùng chung cho cả lúc đầu và lúc tái chế)
    void ShuffleDeck(List<CardData> pileToShuffle)
    {
        for (int i = 0; i < pileToShuffle.Count; i++)
        {
            CardData temp = pileToShuffle[i];
            int r = Random.Range(i, pileToShuffle.Count);
            pileToShuffle[i] = pileToShuffle[r];
            pileToShuffle[r] = temp;
        }
    }

    // Hàm đếm bài (GameManager cần cái này)
    public int GetCardsRemaining()
    {
        // Tổng số bài có thể dùng = bài đang úp + bài trong thùng rác
        return drawPile.Count + discardPile.Count;
    }

    // Hàm rút bài thông minh
    public CardData GetNextCard()
    {
        // Nếu chồng bài rút hết sạch -> Lấy thùng rác ra xào lại
        if (drawPile.Count <= 0)
        {
            if (discardPile.Count > 0)
            {
                // Đổ bài rác vào chồng rút
                drawPile.AddRange(discardPile);
                discardPile.Clear();

                // Xào lên
                ShuffleDeck(drawPile);
                Debug.Log($"<color=yellow>Đã xào lại {drawPile.Count} lá bài từ bài bỏ!</color>");
            }
            else
            {
                Debug.LogError("Hết sạch sành sanh bài rồi! (Draw=0, Discard=0)");
                return null;
            }
        }

        // Rút lá đầu tiên
        CardData card = drawPile[0];
        drawPile.RemoveAt(0);
        return card;
    }

    // Hàm ném bài vào thùng rác (Gọi khi hết ván)
    public void AddToDiscardPile(List<CardData> usedCards)
    {
        discardPile.AddRange(usedCards);
    }
}