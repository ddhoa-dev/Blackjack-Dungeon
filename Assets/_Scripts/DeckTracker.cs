using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static BuffView;

// Only the deck pattern, public cards and discards enter the tracker.
// Never inspect the draw order or the identity of the dealer's second card.
internal sealed class PublicDeck
{
    internal enum State { Unknown, Table, Discard }
    internal readonly List<(CardData card, State state)> Cards = new();
    internal readonly int[] ByValue = new int[12];
    internal int Unknown, Table, Discard;

    internal PublicDeck(List<CardData> pattern,List<CardData> discarded,List<CardData> player,CardData dealerUp)
    {
        var table = new List<CardData>(player);
        if (dealerUp) table.Add(dealerUp);
        var used = new List<CardData>(discarded);
        foreach (var card in pattern)
        {
            if (!card) continue;
            State state;
            if (table.Remove(card)) { state = State.Table; Table++; }
            else if (used.Remove(card)) { state = State.Discard; Discard++; }
            else
            {
                state = State.Unknown;
                Unknown++;
                if (card.value>=0 && card.value<ByValue.Length) ByValue[card.value]++;
            }
            Cards.Add((card,state));
        }
        Cards.Sort((a,b)=>Order(a.card).CompareTo(Order(b.card)));
    }

    private static int Order(CardData c)
    {
        if(c.Rank>0) return (int)c.Suit*100+c.Rank;
        string name = c.name.ToLowerInvariant();
        int rank = c.value==11 ? 1 : name.StartsWith("jack") ? 11 :
            name.StartsWith("queen") ? 12 : name.StartsWith("king") ? 13 : c.value;
        int suit = name.Contains("heart") ? 1 : name.Contains("spade") ? 2 :
            name.Contains("diamond") ? 3 : 0;
        return suit*100+rank;
    }
}

public sealed class DeckTracker : MonoBehaviour
{
    private static DeckTracker current;
    internal static bool Visible => current && current.panel;
    private GameManager gm;
    private RoundController round;
    private BuffView ui;
    private RectTransform root, piles, draw, blocker, panel, window, shuffle, ribbon;
    private TextMeshProUGUI drawCount, caption;
    private readonly GameObject[] backs = new GameObject[3];
    private bool busy, navigation;
    private EventSystem events;
    internal Vector3 DrawPoint => draw.position;
    // Collected cards leave the table below the draw pile, outside the canvas.
    internal Vector3 DiscardPoint => root.TransformPoint(new Vector3(root.rect.xMax+160,-245,0));
    internal float HandWidth => Mathf.Min(1760,root.rect.width-630);

    internal static DeckTracker Attach(GameManager game,RoundController controller)
    {
        if (!game.levelText || !game.levelText.canvas) return null;
        var r = Rect(game.levelText.canvas.rootCanvas.transform,"Deck tracker",0,0,0,0);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        var tracker = r.gameObject.AddComponent<DeckTracker>();
        tracker.Init(game,controller,r);
        return tracker;
    }

    private void Init(GameManager game,RoundController controller,RectTransform rect)
    {
        current = this;
        gm = game;
        round = controller;
        root = rect;
        ui = new BuffView(gm.levelText.font,gm.buffTheme);
        piles = Rect(root,"Deck shortcut",0,0,0,0);
        draw = Frame(piles,"Draw pile",0,0,164,224);
        Button(draw,Open);
        for (int i=2;i>=0;i--)
            backs[i]=Art(draw,gm.cardBackSprite,-i*5,-i*5,136,190,i==0 ? "#FFFFFF" : "#998474").gameObject;
        var tag = Frame(draw,"Deck count",0,106,224,58);
        Button(tag,Open);
        drawCount = ui.Label(tag,"",0,0,212,50,31,Cream);
        shuffle = Art(piles,gm.cardBackSprite,0,0,136,190);
        shuffle.gameObject.SetActive(false);
        blocker = Cover("Card motion","#00000000");
        ribbon = Frame(blocker,"Turn",0,-18,632,98);
        caption = ui.Label(ribbon,"",0,0,600,86,44,Gold);
        blocker.gameObject.SetActive(false);
        OnRectTransformDimensionsChange();
        piles.gameObject.SetActive(false);
    }

    private RectTransform Cover(string name,string color)
    {
        var obj = Box(root,name,0,0,0,0,color);
        obj.anchorMin = Vector2.zero;
        obj.anchorMax = Vector2.one;
        obj.GetComponent<Image>().raycastTarget = true;
        return obj;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (!root || !piles) return;
        piles.anchoredPosition = new Vector2(Mathf.Min(1090,root.rect.width/2-138),-15);
        piles.localScale = Vector3.one*Mathf.Min(1,root.rect.height/1240);
        if (window) window.localScale = Vector3.one*Mathf.Min(1,root.rect.width/2120,root.rect.height/1160);
    }

    private bool Available => !busy && !Visible && Time.timeScale>0 && round.CanInspectBuffs &&
        !(gm.inventoryUI && gm.inventoryUI.inventoryPanel.activeInHierarchy);

    private void Update()
    {
        bool show = (busy || round.ShowPiles) && !Visible;
        if (show!=piles.gameObject.activeSelf)
        {
            piles.gameObject.SetActive(show);
            if (show) Refresh();
        }
        if (Input.GetKeyDown(KeyCode.D))
        {
            if (Visible) CloseIfOpen();
            else Open();
        }
    }

    internal void Refresh()
    {
        int count=gm.playerDeck.drawPile.Count;
        drawCount.text = $"RÚT  <b>{count}</b>  <size=80%>[D]</size>";
        for (int i=0;i<backs.Length;i++) backs[i].SetActive(count>i);
    }

    internal void Busy(bool value)
    {
        busy = value;
        if (value) piles.gameObject.SetActive(true);
        Refresh();
        blocker.gameObject.SetActive(value);
        ribbon.gameObject.SetActive(false);
    }

    internal void Caption(string message)
    {
        ribbon.gameObject.SetActive(true);
        caption.text = "<b>"+message+"</b>";
    }

    internal void Shuffle(float t)
    {
        if (t<=0) Caption("XÁO BÀI");
        shuffle.gameObject.SetActive(t<1);
        shuffle.anchoredPosition = draw.anchoredPosition
            + new Vector2(-125*Mathf.Sin(t*Mathf.PI),-42*Mathf.Sin(2*t*Mathf.PI));
        shuffle.localRotation = Quaternion.Euler(0,0,360*t);
        if (t>=1) ribbon.gameObject.SetActive(false);
    }

    internal System.Collections.IEnumerator ChooseHand(List<CardData> preview,int score,System.Action<bool> answer)
    {
        return Choose("HOURGLASS", "Chọn bộ bài để giữ. Bộ còn lại sẽ vào chồng bỏ.",
            "GIỮ BÀI CŨ", "ĐỔI BÀI", answer, body =>
            {
                ShowHand(body,-300,gm.playerHand,gm.CalculateScore(gm.playerHand));
                ShowHand(body,300,preview,score);
            });
    }

    private void ShowHand(RectTransform body,float x,List<CardData> cards,int score)
    {
        for (int i=0;i<cards.Count;i++)
            Art(body,cards[i].cardImage,x+(i-(cards.Count-1)*.5f)*190,-24,171,238);
        ui.Label(body,score+" điểm",x,147,470,68,43,Gold);
    }

    internal System.Collections.IEnumerator ChooseRescue(ItemData potion,int score,System.Action<bool> answer)
    {
        return Choose("PURPLE POTION", "Dùng 1 bình để cứu Quắc? Mỗi ván chỉ được cứu một lần.",
            "CHẤP NHẬN QUẮC","DÙNG BÌNH",answer,body =>
            {
                Art(body,potion.icon,0,-40,225,225).GetComponent<Image>().preserveAspect = true;
                ui.Label(body,$"{score} điểm  →  {score-2} điểm",0,126,950,92,56,Gold);
            });
    }

    private System.Collections.IEnumerator Choose(string title,string hint,string left,string right,
        System.Action<bool> answer,System.Action<RectTransform> content)
    {
        if (TooltipSystem.current) TooltipSystem.current.Hide();
        root.SetAsLastSibling();
        var overlay = Cover("Item choice","#090514DC");
        var body = Frame(overlay,title,0,0,1320,770);
        body.localScale = Vector3.one*Mathf.Min(1,root.rect.width/1400,root.rect.height/840);
        Art(body,ui.Theme.window,0,0,1316,766);
        Box(body,"Shade",0,0,1220,682,"#150F22EF");
        ui.Label(body,title,0,-280,1100,76,52,Gold);
        ui.Label(body,hint,0,-204,1120,60,34);
        content(body);
        bool? selected = null;
        void Option(string label,int x,bool value)
        {
            var button = Frame(body,label,x,248,510,106);
            Box(button,"Fill",0,0,502,98,value ? "#533568" : "#362636");
            ui.Label(button,label,0,0,480,86,38,value ? Gold : Cream);
            Button(button,()=>{ if (Time.timeScale>0) selected ??= value; });
        }
        Option(left,-300,false);
        Option(right,300,true);
        while (!selected.HasValue) yield return null;
        overlay.gameObject.SetActive(false);
        Destroy(overlay.gameObject);
        answer(selected.Value);
    }

    private bool summary;
    private void Open() => Open(false);

    private void Open(bool overview)
    {
        if (!Available || BuffHUD.Visible) return;
        summary = overview;
        if (TooltipSystem.current) TooltipSystem.current.Hide();
        events = EventSystem.current;
        if (events)
        {
            navigation = events.sendNavigationEvents;
            events.SetSelectedGameObject(null);
            events.sendNavigationEvents = false;
        }
        root.SetAsLastSibling();
        panel = Cover("Deck overview","#0D071BCD");
        window = Frame(panel,"Ledger",0,0,2010,1050);
        OnRectTransformDimensionsChange();
        Art(window,gm.buffTheme.window,0,0,2004,1044);
        Box(window,"Shade",0,0,1910,978,"#100B1ADC");
        Art(window,gm.buffTheme.leather,0,0,1904,972,"#FFFFFF88");
        var exit = gm.buffTheme.close ? Art(window,gm.buffTheme.close,878,-420,80,80)
            : Frame(window,"Close",878,-420,80,80);
        if (!gm.buffTheme.close) ui.Label(exit,"X",0,0,75,75,44);
        Button(exit,()=>CloseIfOpen());

        var tab=Frame(window,"Deck tab",-726,-421,320,63);
        ui.Label(tab,summary?"Trận đấu":"Bộ bài",0,0,310,60,32,Gold);
        Button(tab,()=>{Close(); Open(!summary);});
        var deck = gm.playerDeck;
        bool shared = gm.enemyDeck==deck;
        var up = shared && gm.dealerHand.Count>0 ? gm.dealerHand[0] : null;
        var data = new PublicDeck(deck.Cards,deck.discardPile,gm.playerHand,up);
        ui.Label(window,summary ? "<b>TỔNG QUAN BỘ BÀI</b>" : shared ? "<b>BỘ BÀI CHUNG</b>" : "<b>BỘ BÀI CỦA BẠN</b>",0,-422,1420,80,49,Gold);
        if(summary)
        {
            var tiers=new int[4];
            var suits=new int[4];
            foreach(var c in deck.Cards){tiers[c.Tier]++;suits[(int)c.Suit]++;}
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*420;
                ui.Label(window,$"{ForgeConfig.Metals[i]}   {tiers[i]}",x,-340,410,56,33,i==0?Cream:Metal[i]);
                ui.Label(window,$"{ForgeConfig.Suits[i]}   {suits[i]}   ({100f*suits[i]/deck.Cards.Count:F1}%)",x,-279,410,54,31);
            }
        }
        else
        {
        ui.Label(window,$"<color=#E3D6C3>Chưa lộ   {data.Unknown}</color>       /       <color=#A6C9C6>Trên bàn   {data.Table}</color>       /       Đã bỏ   {data.Discard}",0,-339,1760,69,38);
        string note = shared && gm.dealerHand.Count>1
            ? $"Chưa lộ gồm {deck.drawPile.Count} lá trong chồng rút và 1 lá úp của Dealer."
            : "Các lá được xếp theo chất và hạng. Thứ tự rút được giữ kín.";
        ui.Label(window,note,0,-276,1720,53,30,"#DFCAAF");
        }
        for (int i=0;i<data.Cards.Count;i++)
        {
            var entry = data.Cards[i];
            float x = (i%13-6)*138, y = -175+i/13*140;
            bool used = !summary && entry.state==PublicDeck.State.Discard;
            bool table = !summary && entry.state==PublicDeck.State.Table;
            string color = used ? "#ADA2A1" : table ? "#8DE8DF" : Gold;
            var tile = Box(window,"Card",x,y,96,132,color);
            Art(tile,entry.card.cardImage,0,0,90,126,used ? "#646173" : "#FFFFFF");
            if(summary && entry.card.Tier>0)
            {
                var tag=Box(tile,"Tier",30,46,36,32,Metal[entry.card.Tier]);
                ui.Label(tag,Rank[entry.card.Tier],0,0,36,32,20,Ink);
            }
            if (used || table)
            {
                var tag = Box(tile,"State",0,46,90,32,"#100B1AF5");
                ui.Label(tag,used ? "Đã bỏ" : "Trên bàn",0,0,90,32,19,color);
            }
        }
        Box(window,"Rule",0,324,1750,2,"#976942");
        if(summary)
        {
            for(int i=0;i<data.Cards.Count;i++)
                if(data.Cards[i].state!=PublicDeck.State.Unknown) data.ByValue[data.Cards[i].card.value]++;
        }
        ui.Label(window,summary?"SỐ LÁ THEO ĐIỂM":"SỐ LÁ CHƯA LỘ THEO ĐIỂM",0,349,1600,42,26,Gold);
        for (int i=0;i<10;i++)
        {
            int value = i==0 ? 11 : i+1;
            string rank = i==0 ? "A" : value.ToString();
            ui.Label(window,$"{rank}  <color=#E3D6C3><b>×{data.ByValue[value]}</b></color>",(i-4.5f)*165,393,155,50,32);
        }
        ui.Label(window,"10 gồm cả J, Q, K      •      D  /  ESC   Đóng",0,449,1630,52,28,"#DCC5A9");
    }

    internal static bool CloseIfOpen()
    {
        if (!Visible) return false;
        current.Close();
        return true;
    }

    private void Close()
    {
        if (events) events.sendNavigationEvents = navigation;
        panel.gameObject.SetActive(false);
        Destroy(panel.gameObject);
        panel = null;
        window = null;
    }

    private void OnDisable()
    {
        if (panel) Close();
    }

    private void OnDestroy()
    {
        if (current==this) current=null;
    }
}
