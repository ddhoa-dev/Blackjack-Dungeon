using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static BuffView;

public sealed class ForgeUI : MonoBehaviour
{
    static readonly string[] Names={"CƯỜNG HÓA","THIÊU HỦY","CHUYỂN CHẤT"};
    readonly Dictionary<CardData,CardSuit> picks=new();
    GameManager gm;
    ForgeSession session;
    ForgeConfig cfg;
    ForgeAction mode;
    BuffView ui;
    RectTransform board,content;
    CardData focus;
    List<CardData> stack;
    TMPro.TMP_Text hint;
    int filter=-1;
    bool closed;
    Sequence fx;
    bool navigation;
    EventSystem events;
    const string Ember="#E6AB83", Ash="#D3B99A";

    internal static void Open(GameManager game)
    {
        var cover=Box(game.levelText.canvas.rootCanvas.transform,"Forge",0,0,0,0,"#100914F5");
        cover.anchorMin=Vector2.zero;
        cover.anchorMax=Vector2.one;
        cover.GetComponent<Image>().raycastTarget=true;
        var view=cover.gameObject.AddComponent<ForgeUI>();
        view.gm=game;
        view.events=EventSystem.current;
        if(view.events)
        {
            view.navigation=view.events.sendNavigationEvents;
            view.events.SetSelectedGameObject(null);
            view.events.sendNavigationEvents=false;
        }
        view.ui=new BuffView(game.levelText.font,game.buffTheme);
        view.session=new ForgeSession(game.playerDeck,game.player);
        view.cfg=view.session.Config;
        view.board=Frame(cover,"The Forge",0,0,2440,1290);
        Art(view.board,game.buffTheme.window,0,0,2436,1286);
        Box(view.board,"Iron",0,0,2360,1210,"#180F16F2");
        Art(view.board,game.buffTheme.leather,0,0,2354,1204,"#FFFFFF65");
        view.Fit();
        view.Refresh();
    }

    void OnRectTransformDimensionsChange() { if(board) Fit(); }
    void Fit()
    {
        var size=((RectTransform)transform).rect.size;
        board.localScale=Vector3.one*Mathf.Min(size.x/2500,size.y/1350);
    }

    void Update()
    {
        if(fx!=null && Time.timeScale>0 && Input.GetKeyDown(KeyCode.Space)) fx.Complete();
    }

    void OnDisable()
    {
        fx?.Kill();
        if(events) events.sendNavigationEvents=navigation;
    }

    void Label(Transform parent,string s,float x,float y,float w,float h,float size,string color=Cream)
        => ui.Label(parent,s,x,y,w,h,size,color);

    void Action(Transform parent,string title,float x,float y,float width,float height,
        UnityEngine.Events.UnityAction click,bool active=false,bool enabled=true,bool danger=false)
    {
        var r=Box(parent,title,x,y,width,height,enabled?(active?Gold:"#96633F"):"#58453F");
        Box(r,"Inlay",0,0,width-6,height-6,!enabled?"#281F26":danger?"#852F26":active?"#68382B":"#432426");
        Art(r,ui.Theme.leather,0,0,width-8,height-8,"#FFFFFF42");
        Label(r,"<b>"+title+"</b>",0,0,width-17,height-6,32,!enabled?"#968382":Cream);
        if(enabled) Button(r,click);
    }

    void Clear()
    {
        picks.Clear();
        focus=null;
        stack=null;
        Refresh();
    }

    void Refresh()
    {
        if(content)
        {
            content.gameObject.SetActive(false);
            Destroy(content.gameObject);
        }
        content=Rect(board,"Workbench",0,0,2360,1210);
        Label(content,"<b>LÒ RÈN</b>",-931,-530,410,92,68,Cream);
        Label(content,$"TẦNG {gm.currentLevel}      /      {session.Deck.Cards.Count} LÁ",-422,-525,500,70,34,Ash);
        Label(content,$"ĐIỂM RÈN    <b>{session.Points}/{cfg.points}</b>       •       CHẾ TÁC    <b>{(session.Crafted?0:1)}/1</b>",295,-525,810,75,34);
        string balance=gm.player.InterestBuff==null?$"{gm.player.currentGold}g":gm.player.GoldLabel;
        Label(content,$"<b>{balance}</b>",945,-525,390,78,52,Gold);
        Box(content,"Rule",0,-458,2260,3,"#AB7246");
        for(int i=0;i<3;i++)
        {
            int index=i;
            bool used=i==0?session.Points==0:session.Crafted;
            string subtitle=i==0?$"{cfg.bronze.price}–{cfg.gold.price}g":i==1?$"{session.DestroyPrice}g":$"{cfg.normal.conversion}–{cfg.gold.conversion}g / lá";
            Action(content,Names[i]+"\n<size=75%>"+(used?"Đã dùng":subtitle)+"</size>",-994,-302+i*158,310,130,
                ()=>{mode=(ForgeAction)index;Clear();},(int)mode==i,!used);
        }
        Label(content,"<b>CHI PHÍ RÈN</b>",-994,162,308,60,31,Gold);
        for(int i=1;i<=3;i++)
        {
            var t=cfg.At(i);
            Label(content,$"{ForgeConfig.Metals[i]}   {t.points} điểm   {t.price}g",-994,170+i*55,307,48,28,Metal[i]);
        }
        Box(content,"Rule",0,449,2260,3,"#AB7246");
        hint=ui.Label(content,"Bài cường hóa của cả bạn và Dealer đều giúp bạn khi chốt ván. Chọn lại lá để bỏ chọn.",-254,519,1720,74,32,Ash);
        Action(content,"ĐẾN SHOP   >",928,519,390,88,Leave,true);
        if(picks.Count>0)
            hint.text=string.Join("     /     ",picks.Select(pair=>pair.Key.Title+"  "+(mode==ForgeAction.Convert?
                "> "+ForgeConfig.Suits[(int)pair.Value]:ForgeConfig.Metals[pair.Key.Tier])+"   "+session.Cost(mode,pair.Key)+"g"));
        // Tile captures the current footer text for pointer exit.
        DrawDeck();
        DrawDetail();
        if(stack!=null) DrawStack();
    }

    void DrawDeck()
    {
        var cards=session.Deck.Cards;
        var panel=Frame(content,"Deck",-90,0,1460,850);
        for(int i=-1;i<=3;i++)
        {
            int index=i;
            Action(panel,i<0?"Tất cả":ForgeConfig.Metals[i],(i-1)*246,-362,225,72,
                ()=>{filter=index;Refresh();},filter==i);
        }
        for(int s=0;s<4;s++)
        {
            var suit=(CardSuit)s;
            int count=cards.Count(c=>c.Suit==suit);
            float y=-226+s*157;
            Label(panel,$"<b>{ForgeConfig.Suits[s]}</b>\n{count}",-655,y,114,105,29,s<2?"#FF9A88":Ash);
            for(int rank=1;rank<=13;rank++)
            {
                var group=cards.Where(c=>c.Suit==suit && c.Rank==rank).OrderByDescending(c=>picks.ContainsKey(c))
                    .ThenByDescending(c=>c.Tier==filter).ThenByDescending(c=>c.Tier).ToList();
                float x=-535+(rank-1)*99;
                if(group.Count==0) Box(panel,"Empty",x,y,88,128,"#130C16");
                else Tile(panel,group,x,y);
            }
        }
        Label(panel,$"Thường   {cards.Count(c=>c.Tier==0)}       Đồng   {cards.Count(c=>c.Tier==1)}       Bạc   {cards.Count(c=>c.Tier==2)}       Vàng   {cards.Count(c=>c.Tier==3)}",0,356,1360,65,32,Gold);
    }

    void Tile(Transform parent,List<CardData> group,float x,float y)
    {
        var c=group[0];
        bool selected=picks.ContainsKey(c);
        var tile=Box(parent,c.Title,x,y-(selected?9:0),96,137,selected?(mode==ForgeAction.Destroy?"#FF5432":Gold):"#533938");
        bool dim=filter>=0 && c.Tier!=filter || mode==ForgeAction.Upgrade && !session.CanUpgrade(c);
        Art(tile,c.cardImage,0,0,88,129,dim&&!selected?"#837788":"#FFFFFF");
        if(group.Count>1)
        {
            var badge=Box(tile,"Count",25,49,48,36,"#231428");
            Label(badge,"×"+group.Count,0,0,48,36,25,Gold);
        }
        if(selected)
        {
            var tag=Box(tile,"Selected",0,0,90,40,"#321729EE");
            Label(tag,mode==ForgeAction.Convert?ForgeConfig.Suits[(int)picks[c]]:mode==ForgeAction.Destroy?"X":"+1",0,0,88,40,27,Gold);
        }
        Button(tile,()=>{
            if(group.Count>1){stack=group;Refresh();}
            else Pick(c);
        });
        var trigger=tile.gameObject.AddComponent<EventTrigger>();
        string originalHint=hint.text;
        var enter=new EventTrigger.Entry{eventID=EventTriggerType.PointerEnter};
        enter.callback.AddListener(_=>{
            tile.localScale=Vector3.one*1.06f;
            hint.text=$"{c.Title}   •   {ForgeConfig.Metals[c.Tier]}     /     {cfg.Effect(c.Suit,c.Tier)}";
        });
        trigger.triggers.Add(enter);
        var exit=new EventTrigger.Entry{eventID=EventTriggerType.PointerExit};
        exit.callback.AddListener(_=>{tile.localScale=Vector3.one;if(tile.gameObject.activeInHierarchy) hint.text=originalHint;});
        trigger.triggers.Add(exit);
    }

    void Pick(CardData c)
    {
        stack=null;
        if(picks.Remove(c)) focus=picks.Keys.LastOrDefault();
        else
        {
            focus=c;
            if(mode==ForgeAction.Destroy) picks.Clear();
            if(mode==ForgeAction.Destroy || mode==ForgeAction.Upgrade && session.CanUpgrade(c)) picks.Add(c,c.Suit);
        }
        Refresh();
    }

    void DrawDetail()
    {
        var p=Frame(content,"Anvil",902,0,498,850);
        Label(p,"<b>"+Names[(int)mode]+"</b>",0,-365,462,66,38,Gold);
        bool convert=mode==ForgeAction.Convert;
        bool upgrade=mode==ForgeAction.Upgrade;
        if(focus)
        {
            var c=focus;
            CardSuit suit=picks.TryGetValue(c,out var chosen)?chosen:c.Suit;
            int tier=upgrade?Mathf.Min(3,c.Tier+1):c.Tier;
            if(mode==ForgeAction.Destroy) Art(p,c.cardImage,0,-220,134,188);
            else
            {
                Art(p,c.cardImage,-105,-220,130,182);
                Label(p,">",0,-220,48,60,40,Gold);
                Art(p,cfg.Face(c.Rank,suit,tier),105,-220,130,182);
            }
            Label(p,c.Title+"   •   "+ForgeConfig.Metals[c.Tier],0,-95,455,55,30);
            Label(p,cfg.Effect(suit,tier),0,-36,460,64,27,Ember);
            if(convert)
            {
                for(int i=0;i<4;i++)
                {
                    var target=(CardSuit)i;
                    Action(p,ForgeConfig.Suits[i],(i-1.5f)*113,38,108,64,()=>{
                        picks[c]=target;
                        Refresh();
                    },target==suit,target!=c.Suit && (picks.ContainsKey(c)||picks.Count<cfg.conversions));
                }
            }
            if(convert && picks.Count>0)
            {
                var cards=session.Deck.Cards;
                var target=picks.Values.Last();
                int oldCount=cards.Count(a=>a.Suit==target);
                int newCount=cards.Count(a=>(picks.TryGetValue(a,out var dest)?dest:a.Suit)==target);
                Label(p,$"{ForgeConfig.Suits[(int)target]}   {oldCount} > {newCount} lá",0,88,443,32,24,Gold);
            }
            if(mode==ForgeAction.Destroy)
            {
                var cards=session.Deck.Cards;
                int ten=cards.Count(a=>a.value==10),n=cards.Count;
                Label(p,$"Bộ bài   {n} > {n-1} lá\nBài 10 điểm   {100f*ten/n:F1}% > {100f*(ten-(c.value==10?1:0))/(n-1):F1}%",0,39,460,80,27);
            }
        }
        else Label(p,upgrade?$"Mỗi lá lên tối đa một cấp trong lần ghé này.\n\nRèn Rô thường lên Đồng được hoàn ngay {cfg.diamondBronzeRefund}g mỗi lá.":convert?
            $"Chọn lá, rồi chọn chất mới.\n\nĐổi tối đa {cfg.conversions} lá một lượt.\nGiữ nguyên hạng và cấp.":$"Loại một lá khỏi bộ bài cho đến hết run.\n\nGiữ ít nhất {cfg.minCards} lá.",0,-148,412,316,33);
        string error=session.Quote(mode,picks,out int price,out int points,out int refund);
        if(refund>0)
            Label(p,$"Hoàn {refund}g   •   Thực chi {price-refund}g",0,40,456,60,29,"#A9D6B3");
        if(convert && focus && !picks.ContainsKey(focus)) error=picks.Count>=cfg.conversions?"Đã đủ lá. Chọn lại để bỏ.":"Chọn chất mới";
        if(upgrade && focus && picks.Count==0 && !session.CanUpgrade(focus)) error="Không thể rèn thêm lá này";
        Label(p,$"Đã chọn {picks.Count} lá"+(upgrade?$"   /   {points} điểm":""),0,117,455,52,30);
        int balanceAfter=gm.player.currentGold-price+refund;
        string info=error??$"Còn lại {balanceAfter}g";
        if(error==null)
        {
            int gold=gm.player.currentGold;
            if(gm.player.InterestBuff!=null)
                info+=$"   Lãi: {gm.player.InterestAt(gold)}g > {gm.player.InterestAt(balanceAfter)}g";
            foreach(var b in gm.player.activeBuffs)
                if(b.data is Buff_GoldPower power)
                {
                    int stacks(int g)=>Mathf.Min(power.maxGoldCap,g)/50;
                    int before=stacks(gold),after=stacks(balanceAfter);
                    if(after<before) info+=$"\n{power.buffName}: {before} > {after} cộng dồn";
                }
        }
        Label(p,info,0,184,460,82,29,error==null?Gold:"#FFAC91");
        Action(p,"CHỌN LẠI",0,265,428,65,Clear);
        Action(p,$"{Names[(int)mode]}   {price}g",0,355,428,89,Confirm,true,error==null,mode==ForgeAction.Destroy);
    }
    RectTransform Modal(string text)
    {
        var veil=Box(content,"Modal",0,0,2440,1290,"#100917E9");
        veil.GetComponent<Image>().raycastTarget=true;
        var dialog=Frame(veil,"Confirm",0,0,1010,540);
        Label(dialog,text,0,-106,920,230,40,Gold);
        Action(dialog,"QUAY LẠI",-220,153,365,84,()=>{stack=null;Refresh();});
        return dialog;
    }

    void DrawStack()
    {
        var dialog=Modal("");
        Label(dialog,"Chọn một bản",0,-192,800,60,40,Gold);
        for(int i=0;i<stack.Count;i++)
            Tile(dialog,new List<CardData>{stack[i]},(i-(stack.Count-1)*.5f)*153,-38);
    }

    void Leave()
    {
        if(session.Crafted && session.Points==0){Close();return;}
        var d=Modal("Đến Shop?\nĐiểm rèn và lượt chế tác còn lại sẽ mất.");
        Action(d,"ĐẾN SHOP",220,153,365,84,Close,true);
    }

    void Close()
    {
        if(closed) return;
        closed=true;
        gameObject.SetActive(false);
        Destroy(gameObject);
        gm.ShowShop();
    }

    void Confirm()
    {
        if(mode==ForgeAction.Destroy || mode==ForgeAction.Convert && picks.Count<cfg.conversions)
        {
            var d=Modal(mode==ForgeAction.Destroy?
                $"Thiêu hủy {focus.Title} {ForgeConfig.Metals[focus.Tier]} với {session.DestroyPrice}g?\nMất lá và mọi cấp rèn đến hết run.":
                "Chỉ đổi một lá?\nBạn sẽ dùng hết lượt chế tác.");
            Action(d,"XÁC NHẬN",220,153,365,84,Commit,true,mode!=ForgeAction.Destroy || focus!=null,mode==ForgeAction.Destroy);
        }
        else Commit();
    }

    void Commit()
    {
        if(closed || fx!=null) return;
        var before=picks.Keys.Select(c=>c.cardImage).ToArray();
        if(!session.Apply(mode,picks)){Clear();return;}
        bool burn=mode==ForgeAction.Destroy;
        SfxManager.Play(burn?Sfx.Burn:mode==ForgeAction.Convert?Sfx.Flip:Sfx.Strike);
        var veil=Box(content,"Forging",0,0,2440,1290,"#14080CF4");
        Label(veil,"Chạm để bỏ qua",0,325,700,66,30,Ash);
        fx=DOTween.Sequence();
        Button(veil,()=>fx?.Complete());
        int index=0;
        foreach(var c in picks.Keys)
        {
            float x=(index-(picks.Count-1)*.5f)*300;
            var plate=Box(veil,"Glow",x,0,244,342,Gold);
            var image=Art(plate,before[index++],0,0,232,330).GetComponent<Image>();
            plate.localScale=Vector3.one*.3f;
            fx.Insert(0,plate.DOScale(1,.22f).SetEase(Ease.OutBack));
            if(burn)
            {
                fx.Insert(.22f,image.DOColor(Tint("#FF4912"),.23f));
                fx.Insert(.45f,plate.DOScale(0,.45f).SetEase(Ease.InBack));
            }
            else
            {
                fx.Insert(.23f,plate.DOScaleX(.02f,.15f));
                fx.InsertCallback(.39f,()=>image.sprite=c.cardImage);
                fx.Insert(.4f,plate.DOScaleX(1,.2f));
                fx.Insert(.88f,plate.DOScale(.05f,.18f));
            }
            for(int i=0;i<14;i++)
            {
                var spark=Box(veil,"Ember",x,0,9,16,i%2==0?Gold:Ember);
                spark.localScale=Vector3.zero;
                float angle=i*2.4f;
                fx.Insert(.39f,spark.DOScale(1,.07f));
                fx.Insert(.39f,spark.DOAnchorPos(new Vector2(x+Mathf.Cos(angle)*230,Mathf.Sin(angle)*300),.47f));
                fx.Insert(.69f,spark.DOScale(0,.17f));
            }
        }
        fx.OnComplete(()=>{fx=null;Clear();});
    }
}
