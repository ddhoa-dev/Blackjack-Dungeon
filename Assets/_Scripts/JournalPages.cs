using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BuffView;

internal sealed class JournalPages
{
    private const string Pen = "#352018", Red = "#772819", Bronze = "#86532F";
    private const int Capacity = 12;
    private static readonly string[] Chapters = { "ITEM", "ELITE", "BUFF", "LÒ RÈN" };
    private static readonly string[] Headings = { "VẬT PHẨM", "QUÁI TINH ANH", "BỔ TRỢ", "BÀI VÀ LÒ RÈN" };
    private readonly BuffView ui;
    private readonly JournalArt art;
    private readonly RectTransform left, right, selected;
    private readonly RectTransform[] tabs = new RectTransform[4];
    private readonly Image[] icons = new Image[Capacity];
    private readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[Capacity];
    private readonly TextMeshProUGUI heading, counter;
    private readonly GameObject previous, next;
    private RectTransform detail;
    private int first = -1;

    internal JournalPages(Transform book, BuffView ui, JournalArt art, Action<int> change,
        Action<int> select, Action<int> step, Action close)
    {
        this.ui = ui;
        this.art = art;
        Box(book,"Shadow",8,22,2010,1130,"#0C0309AB");
        var cover = Frame(book,"Leather binding",0,0,2010,1130);
        Art(cover,art.leather,0,0,1996,1116);
        Box(cover,"Gilt edges",0,0,1954,1074,"#AB7743");
        Box(cover,"Page edges",0,-4,1944,1060,"#744128");
        left = Paper(cover,-1);
        right = Paper(cover,1);
        Box(cover,"Spine",0,0,6,1056,"#432413");
        for (int i=0; i<tabs.Length; i++)
        {
            int section = i;
            var tab = Frame(book,Chapters[i],-775+i*284,-582,268,96);
            tabs[i] = tab;
            ui.Label(tab,"<b>"+Chapters[i]+"</b>",0,0,238,62,35,Gold);
            Button(tab,() => change(section));
        }
        Control(book,art.close,"X",955,-516,94,close);
        ui.Label(left,"<b>SỔ TAY HẦM NGỤC</b>",0,-435,795,78,49,Pen);
        Rule(left,-383);
        heading = ui.Label(left,"",0,-336,760,62,32,Red);
        selected = Box(left,"Selected entry",0,0,266,180,"#73240C23");
        Box(selected,"Top border",0,-89,266,3,Red);
        Box(selected,"Bottom border",0,89,266,3,Red);
        for (int i=0; i<Capacity; i++)
        {
            int cell = i;
            var p = Position(i);
            var hit = Box(left,"Entry "+i,p.x,p.y,268,180,"#00000000");
            Button(hit,() => select(first+cell));
            hit.gameObject.AddComponent<BuffIconUI>();
            icons[i] = Illustration(hit,-25,108);
            labels[i] = ui.Label(hit,"",0,57,261,61,27,Pen);
        }
        ui.Label(left,"Tab   Đổi mục       /       Esc   Đóng sổ",0,472,810,55,27,Pen);
        previous = Control(right,art.previous,"<",-170,448,70,() => step(-1));
        next = Control(right,art.next,">",170,448,70,() => step(1));
        counter = ui.Label(right,"",0,447,248,60,32,Pen);
        Art(right,art.ink,355,417,140,140);
    }

    private RectTransform Paper(Transform parent,int side)
    {
        var sheet = Box(parent,"Parchment",side*480,-6,960,1044,"#F1D5A1");
        var grain = Art(sheet,art.paper,0,0,960,1044,"#FFFFFF51");
        grain.localScale = new Vector3(side,1,1);
        for (int i=0;i<5;i++)
        {
            float w = 82-i*18;
            Box(sheet,"Fold",-side*(480-w/2),0,w,1044,"#36140719");
        }
        return sheet;
    }

    private GameObject Control(Transform parent, Sprite sprite, string title, float x,float y,float size,Action action)
    {
        var r = sprite ? Art(parent,sprite,x,y,size,size) : Frame(parent,title,x,y,size,size);
        if (!sprite) ui.Label(r,title,0,0,size-8,size-8,36,Gold);
        Button(r,() => action());
        r.gameObject.AddComponent<BuffIconUI>();
        return r.gameObject;
    }

    private static void Rule(Transform parent, float y)
    {
        foreach (int side in new[]{-1,1}) Box(parent,"Rule",side*186,y,332,2,Bronze);
        Box(parent,"Diamond",0,y,15,15,Red).localRotation = Quaternion.Euler(0,0,45);
    }

    private Image Illustration(Transform parent,float y,float size)
    {
        var basePlate = Box(parent,"Portrait",0,y,size,size,"#291B19");
        var image = Box(basePlate,"Art",0,0,size-10,size-10,"#FFFFFF").GetComponent<Image>();
        image.preserveAspect = true;
        Art(basePlate,art.frame,0,0,size,size);
        return image;
    }

    private static Vector2 Position(int cell) => new Vector2((cell%3-1)*282,-204+cell/3*187);

    internal void ShowChapter(int section, List<ScriptableObject> entries, int index)
    {
        for (int i=0;i<tabs.Length;i++)
        {
            bool active = i==section;
            tabs[i].anchoredPosition = new Vector2(-775+i*284,active ? 596 : 566);
            tabs[i].GetChild(0).GetComponent<Image>().color = Tint(active ? "#7B2B1F" : "#392123");
        }
        heading.text = $"<b>{Headings[section]}</b>   /   {entries.Count:00}";
        first = -1;
        previous.SetActive(entries.Count>1);
        next.SetActive(entries.Count>1);
        selected.gameObject.SetActive(entries.Count>0);
        ShowEntry(entries,index);
    }

    private static string Title(ScriptableObject entry)
    {
        string title = entry switch {
            ItemData item => item.itemName, EnemyData enemy => enemy.enemyName,
            BuffData buff => buff.buffName, ForgeConfig => "Rèn bài", _ => null
        };
        return string.IsNullOrWhiteSpace(title) ? entry.name : title;
    }

    private static Sprite SpriteOf(ScriptableObject entry) => entry switch {
        ItemData item => item.icon, EnemyData enemy => enemy.portrait, BuffData buff => buff.icon, ForgeConfig forge => forge.Face(1,CardSuit.Spade,3), _ => null
    };

    internal void ShowEntry(List<ScriptableObject> entries,int index)
    {
        int start = index/Capacity*Capacity;
        if (start != first)
        {
            first = start;
            for (int i=0;i<Capacity;i++)
            {
                bool visible = first+i<entries.Count;
                labels[i].transform.parent.gameObject.SetActive(visible);
                if (!visible) continue;
                var asset = entries[first+i];
                icons[i].sprite = SpriteOf(asset);
                icons[i].enabled = icons[i].sprite != null;
                labels[i].text = "<b>"+Title(asset)+"</b>";
            }
        }
        if (detail)
        {
            detail.DOKill();
            detail.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(detail.gameObject);
        }
        detail = Rect(right,"Entry details",0,0,960,1044);
        counter.text = "";
        if (entries.Count == 0)
        {
            ui.Label(detail,"Chưa có dữ liệu.",0,0,760,100,42,Pen);
            return;
        }
        Vector2 p = Position(index%Capacity);
        selected.anchoredPosition = new Vector2(p.x,-p.y);
        var entry = entries[index];
        counter.text = $"<b>{index+1:00}</b>  /  {entries.Count:00}";
        if (entry is BuffData buff) DrawBuff(buff);
        else if(entry is ForgeConfig cfg) DrawForge(cfg);
        else DrawProfile(entry);
        detail.anchoredPosition = new Vector2(26,0);
        detail.DOAnchorPosX(0,.16f).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    private void DrawForge(ForgeConfig cfg)
    {
        ui.Label(detail,"<b>LÒ RÈN</b>",0,-433,760,80,54,Pen);
        Rule(detail,-383);
        ui.Label(detail,$"Sau mỗi Elite, dùng Gold để rèn bài trước khi vào Shop. Mỗi lần có {cfg.points} điểm rèn và 1 lượt chế tác. Mỗi lá chỉ lên một cấp.",0,-301,772,137,31,Pen);
        for(int i=1;i<=3;i++)
        {
            int x=(i-2)*250;
            var t=cfg.At(i);
            Art(detail,cfg.Face(1,CardSuit.Heart,i),x,-151,95,133);
            ui.Label(detail,$"<b>{ForgeConfig.Metals[i]}</b>\n{t.points} điểm • {t.price}g",x,-39,243,84,29,Red);
        }
        var a=cfg.bronze;
        var b=cfg.silver;
        var c=cfg.gold;
        string text=$"Cơ   Thắng hồi {a.heal}/{b.heal}/{c.heal} HP + {a.healPercent}/{b.healPercent}/{c.healPercent}% cược.\n"+
            $"Bích   Thắng tăng {a.attack}/{b.attack}/{c.attack}% sát thương.\n"+
            $"Chuồn   Thua giảm {a.block}/{b.block}/{c.block}% cược, tối đa {cfg.blockLimit}%.\n"+
            $"Rô   Mọi kết quả nhận {a.gold}/{b.gold}/{c.gold}g, tối đa {cfg.goldLimit}g/màn.\n"+
            $"Rèn Rô thường lên Đồng hoàn {cfg.diamondBronzeRefund}g/lá.\nBài của cả hai bên đều có lợi cho bạn.";
        ui.Label(detail,text,0,114,780,207,31,Pen,true);
        Rule(detail,235);
        ui.Label(detail,$"Chọn thiêu hủy 1 lá ({cfg.destroyBase}–{cfg.destroyLimit}g, giữ ≥{cfg.minCards} lá) hoặc đổi chất tối đa {cfg.conversions} lá ({cfg.normal.conversion}/{a.conversion}/{b.conversion}/{c.conversion}g mỗi lá). Đổi chất giữ cấp, tối đa {cfg.copies} bản cùng hạng và chất.",0,321,780,145,30,Red);
    }

    private void DrawProfile(ScriptableObject entry)
    {
        var item = entry as ItemData;
        var enemy = entry as EnemyData;
        string stat = item ? $"Giá gốc   {item.price} vàng" : $"HP cơ bản   {enemy.baseHP}";
        string text = item ? item.description : enemy.abilityLogic ? enemy.abilityLogic.description : "";
        ui.Label(detail,item ? "VẬT PHẨM CỬA HÀNG" : "QUÁI TINH ANH",0,-438,740,62,32,Red);
        var portrait = Illustration(detail,-245,272);
        portrait.sprite = SpriteOf(entry);
        portrait.enabled = portrait.sprite != null;
        ui.Label(detail,"<b>"+Title(entry)+"</b>",0,-44,800,96,54,Pen);
        ui.Label(detail,"<b>"+stat+"</b>",0,34,750,62,37,Red);
        Rule(detail,95);
        ui.Label(detail,item ? "<b>CÔNG DỤNG</b>" : "<b>NỘI TẠI</b>",0,151,740,60,30,Red);
        var body = ui.Label(detail,string.IsNullOrWhiteSpace(text) ? "Chưa có mô tả." : text,0,286,768,194,37,Pen);
        body.alignment = TextAlignmentOptions.Top;
    }

    private void DrawBuff(BuffData buff)
    {
        var portrait = Illustration(detail,-362,168);
        portrait.sprite = buff.icon;
        portrait.enabled = buff.icon != null;
        ui.Label(detail,"<b>"+Title(buff)+"</b>",0,-215,816,92,49,Pen);
        ui.Label(detail,Category(buff),0,-140,760,50,33,Red);
        Rule(detail,-92);
        for (int level=1; level<=BuffData.MaxLevel; level++)
        {
            float y = -40+(level-1)*158;
            ui.Label(detail,"<b>CẤP "+Rank[level]+"</b>",0,y,780,48,30,Red,true);
            string text = buff.GetDescription(level).Trim().Replace("color=red","color=#8B2116")
                .Replace("color=green","color=#185334").Replace("color=yellow","color=#773900")
                .Replace("color=grey","color=#533942");
            var body = ui.Label(detail,text,0,y+78,780,106,32,Pen,true);
            body.alignment = TextAlignmentOptions.TopLeft;
        }
    }
}
