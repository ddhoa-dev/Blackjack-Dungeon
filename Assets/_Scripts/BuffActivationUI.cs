using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BuffView;

// Reuse the same canvas elements across all rounds. Coordinates are relative to the root canvas.
internal sealed class BuffActivationUI
{
    private readonly GameManager gm;
    private readonly BuffView view;
    private readonly RectTransform root, banner, meter, badge, guard, flash;
    private readonly Image icon;
    private readonly CanvasGroup visibility;
    private readonly TextMeshProUGUI title, amount, counter, hint, popup, heal, order;
    private readonly RectTransform[] sparks = new RectTransform[20];
    private readonly Image[] lights = new Image[20];
    private readonly List<(RectTransform card, Vector2 origin, Image rim)> cards = new();
    private readonly List<Image> rims = new();
    private static readonly Color Amber = Tint("#FFD06D"), Ice = Tint("#83EAFF"), Red = Tint("#FF886C");
    private Vector2 source, destination;
    private RectTransform portrait;
    private Vector2 portraitOrigin;
    private Color accent;
    private bool attack, charging, blocked, fatal;
    private int combo;
    private Transform highlight;
    private Vector3 scale;
    private Color labelColor;
    private TMP_Text text;
    private bool showDelta;
    private bool toss, coins;
    private string delta;

    internal BuffActivationUI(GameManager game, Canvas canvas)
    {
        gm = game;
        view = new BuffView(gm.levelText.font,gm.buffTheme);
        root = Rect(canvas.transform,"Combat effects",0,0,0,0);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        visibility = root.gameObject.AddComponent<CanvasGroup>();
        var backdrop = Box(root,"Focus",0,0,0,0,"#08041648").GetComponent<Image>();
        backdrop.rectTransform.anchorMin = Vector2.zero;
        backdrop.rectTransform.anchorMax = Vector2.one;
        backdrop.raycastTarget = true;

        meter = Frame(root,"Damage",0,-605,440,122);
        counter = view.Label(meter,"",0,0,411,112,70);
        banner = Frame(root,"Activation",0,-14,1040,153);
        Art(banner,gm.buffTheme.leather,0,0,1030,143,"#FFFFFFAB");
        badge = Box(banner,"Seal",-430,0,126,126,"#140F24");
        icon = Box(badge,"Icon",0,0,114,114,"#FFFFFF").GetComponent<Image>();
        icon.preserveAspect = true;
        Art(badge,gm.buffTheme.slot,0,0,126,126);
        title = view.Label(banner,"",0,0,650,76,48,Cream,true);
        amount = view.Label(banner,"",365,0,259,110,68);
        order = view.Label(banner,"",-48,-39,590,48,27);
        hint = view.Label(root,"SPACE    /    Bỏ qua",0,0,640,60,30,Cream);
        guard = Rim("Ward", Ice);
        guard.sizeDelta = new Vector2(320,320);
        flash = Box(root,"Impact flash",0,0,292,292,"#FFFFFF");
        popup = view.Label(root,"",0,0,460,135,85);
        heal = view.Label(root,"",0,0,360,100,59,"#83FFC1");
        foreach (var label in new[]{popup,heal})
        {
            label.fontStyle = FontStyles.Bold;
            label.outlineWidth = .18f;
            label.outlineColor = new Color32(32,13,26,255);
        }
        for (int i=0;i<sparks.Length;i++)
        {
            float size = i<3 ? 28-i*5 : 8+i%4*3;
            sparks[i] = Box(root,"Ember",0,0,size,size,"#FFFFFF");
            sparks[i].localRotation = Quaternion.Euler(0,0,45);
            lights[i] = sparks[i].GetComponent<Image>();
        }
        root.gameObject.SetActive(false);
    }

    private Vector2 At(Transform target) => root.InverseTransformPoint(target.position);
    private Vector2 Inside(Vector2 point, float pad)
    {
        Vector2 limit = Vector2.Max(root.rect.size*.5f-Vector2.one*pad,Vector2.zero);
        return new Vector2(Mathf.Clamp(point.x,-limit.x,limit.x),Mathf.Clamp(point.y,-limit.y,limit.y));
    }

    internal void Begin(bool attacking,bool bust,int count)
    {
        attack = attacking;
        charging = false;
        blocked = false;
        combo = 0;
        visibility.alpha = 1f;
        root.gameObject.SetActive(true);
        root.SetAsLastSibling();
        if (gm.notificationText)
        {
            gm.notificationText.DOKill();
            gm.notificationText.alpha = 0;
        }
        if (gm.resultText) gm.resultText.text = "";
        var face = attack ? gm.enemy.portraitImage : gm.heroPortraitUI;
        portrait = face ? face.rectTransform : null;
        if (portrait) portraitOrigin = portrait.anchoredPosition;
        destination = portrait ? At(portrait) : new Vector2(attack ? 980 : -980,490);
        guard.anchoredPosition = flash.anchoredPosition = destination;
        source = gm.betAmountText ? At(gm.betAmountText.transform.parent)
            : new Vector2(0, root.rect.height / 2 - 68);
        meter.anchoredPosition = source;
        hint.rectTransform.anchoredPosition = new Vector2(root.rect.width/2-365,-root.rect.height/2+90);
        hint.gameObject.SetActive(count>0);
        meter.gameObject.SetActive(true);
        popup.gameObject.SetActive(false);
        heal.gameObject.SetActive(false);
        guard.gameObject.SetActive(false);
        flash.gameObject.SetActive(false);
        banner.gameObject.SetActive(true);
        badge.gameObject.SetActive(false);
        title.rectTransform.anchoredPosition = Vector2.zero;
        title.alignment = TextAlignmentOptions.Center;
        title.text = attack ? "THẮNG" : bust ? "QUẮC!" : "THUA";
        amount.text = order.text = "";
        accent = attack ? Amber : Ice;
        Paint(gm.currentBet);
        HideSparks();
    }

    private void Paint(int value)
    {
        counter.SetText("DMG  {0}",value);
        counter.color = accent;
        banner.GetComponent<Image>().color = accent;
    }

    private int shownSmallCards;
    private string stepOrder;

    internal void ShowStep(CombatEffectStep step,int index,int count)
    {
        ClearHighlights();
        bool reduction = step.After < step.Before;
        bool bad = attack == reduction;
        accent = step.Buff is Buff_Berserker ? Tint("#FF705D") :
            step.Buff is Buff_Overheal ? Tint("#82E6CA") : bad ? Red : attack ? Amber : Ice;
        SfxManager.Combo(bad ? Sfx.Deny : attack ? Sfx.Buff : Sfx.Block,index);
        icon.sprite = step.Icon;
        badge.gameObject.SetActive(step.Icon != null);
        order.text = (step.Enemy ? "NỘI TẠI ĐỊCH" : "KÍCH HOẠT") + $"    {index+1} / {count}";
        stepOrder = order.text;
        shownSmallCards = 0;
        order.color = amount.color = accent;
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.rectTransform.anchoredPosition = new Vector2(-14,-19);
        string rank = step.Level > 0 ? "  " + Rank[step.Level] : "";
        title.text = "<b>"+step.Title+rank+"</b>";
        if (step.Buff && !bad) combo++;
        delta = (step.After-step.Before).ToString("+0;-0;0");
        toss = step.Buff is Buff_HitOrMiss;
        coins = step.Buff is Buff_GoldPower;
        showDelta = !toss;
        amount.text = toss ? "?" : delta;
        guard.gameObject.SetActive(!attack && reduction);
        if (step.Suit.HasValue) MarkCards(false,step.Suit);
        else if (step.Buff is Buff_SmallCards)
            MarkHand(gm.playerHand, gm.playerHandArea, false, null, smallOnly: true);
        else if (step.Buff is Buff_CardSynergy || step.Buff is Buff_FiveCardCharlie)
            MarkCards(step.Buff is Buff_FiveCardCharlie);
        if (step.Buff is Buff_ConditionalDamage) Focus(gm.scoreText);
        if (step.Buff is Buff_Defense) Focus(gm.enemyScoreText);
        if (coins && gm.shopManager) Focus(gm.shopManager.playerGoldText);
        if (step.Buff is Buff_DoubleDamage && gm.doubleButton)
        {
            highlight = gm.doubleButton.transform;
            scale = highlight.localScale;
        }
    }

    private void Focus(TMP_Text label)
    {
        if (!label) return;
        text = label;
        labelColor = text.color;
        text.color = accent;
        highlight = label.transform;
        scale = highlight.localScale;
    }

    private RectTransform Rim(string name, Color color)
    {
        var frame = Box(root,name,0,0,0,0,"#00000000");
        color.a = .11f;
        frame.GetComponent<Image>().color = color;
        color.a = 1;
        for (int i=0;i<4;i++)
        {
            bool vertical = i<2;
            int side = i%2;
            var strip = Box(frame,"Edge",0,0,vertical ? 7 : 0,vertical ? 0 : 7,"#FFFFFF");
            strip.anchorMin = vertical ? new Vector2(side,0) : new Vector2(0,side);
            strip.anchorMax = vertical ? new Vector2(side,1) : new Vector2(1,side);
            strip.GetComponent<Image>().color = color;
        }
        return frame;
    }

    private void MarkCards(bool all, CardSuit? suit=null)
    {
        MarkHand(gm.playerHand,gm.playerHandArea,all,suit);
        if (suit.HasValue) MarkHand(gm.dealerHand,gm.dealerHandArea,false,suit);
    }

    private void MarkHand(List<CardData> hand, Transform area, bool all, CardSuit? suit, bool smallOnly=false)
    {
        for (int i=0; i<hand.Count && i<area.childCount; i++)
        {
            if (smallOnly && !Buff_SmallCards.Qualifies(hand[i])) continue;
            bool match = smallOnly || all || (suit.HasValue && hand[i].Tier>0 && hand[i].Suit==suit);
            for (int j=0; !suit.HasValue && !match && j<hand.Count; j++)
                match = i!=j && hand[i].value == hand[j].value;
            if (!match) continue;
            var card = area.GetChild(i) as RectTransform;
            if (!card) continue;
            if (rims.Count == cards.Count)
            {
                rims.Add(Rim("Resonance",Amber).GetComponent<Image>());
            }
            var image = rims[cards.Count];
            image.gameObject.SetActive(true);
            cards.Add((card,card.anchoredPosition,image));
        }
    }

    internal void AnimateStep(CombatEffectStep step,float t)
    {
        float pulse = Mathf.Sin(t*Mathf.PI);
        float k = Mathf.Clamp01((t-(toss ? .48f : .12f))/(toss ? .45f : .66f));
        Paint(Mathf.RoundToInt(Mathf.Lerp(step.Before,step.After,1-Mathf.Pow(1-k,3))));
        if (step.Buff is Buff_SmallCards && cards.Count > 0)
        {
            int shown = Mathf.Min(cards.Count, 1 + (int)(t * 1.35f / .08f));
            if (shown != shownSmallCards)
            {
                shownSmallCards = shown;
                order.text = $"{stepOrder}    •    {shown} lá  +{shown * Buff_SmallCards.PercentPerCard(step.Level)}%";
            }
        }
        meter.localScale = Vector3.one*(1+.13f*pulse);
        banner.localScale = Vector3.one*(.97f+.065f*pulse);
        float spin = toss && t<.5f ? Mathf.Abs(Mathf.Cos(6*Mathf.PI*t)) : 1;
        badge.localScale = new Vector3(spin,1,1)*(1+.16f*pulse);
        if (!showDelta && t>=.48f) { showDelta=true; amount.text=delta; }
        if (highlight) highlight.localScale = scale*(1+.17f*pulse);
        guard.localScale = Vector3.one*(1+.10f*pulse);
        for (int i=0;i<cards.Count;i++)
        {
            var c = cards[i];
            float lift = Mathf.Sin(Mathf.PI*Mathf.Clamp01(t*1.35f-.08f*i));
            c.card.anchoredPosition = c.origin+Vector2.up*(43*lift);
            c.rim.rectTransform.anchoredPosition = At(c.card);
            c.rim.rectTransform.sizeDelta = c.card.rect.size*(c.card.lossyScale.x/root.lossyScale.x);
        }
        Vector2 origin = coins && highlight ? At(highlight) : banner.anchoredPosition;
        for (int i=0;i<sparks.Length;i++)
        {
            float u = Mathf.Clamp01(t*1.35f-.018f*i);
            var p = Vector2.Lerp(origin,source,u);
            p.x += Mathf.Sin(u*Mathf.PI)*(i%2==0?1:-1)*(50+13*i);
            Spark(i,p,Mathf.Sin(u*Mathf.PI));
        }
    }

    private void Spark(int i,Vector2 point,float alpha)
    {
        sparks[i].anchoredPosition = point;
        var color = i==0 ? Color.white : accent;
        color.a = Mathf.Clamp01(alpha);
        lights[i].color = color;
    }

    private void HideSparks()
    {
        foreach (var light in lights) light.color = Color.clear;
    }

    private void ClearHighlights()
    {
        if (highlight) highlight.localScale = scale;
        if (text) text.color = labelColor;
        highlight = null;
        text = null;
        foreach (var c in cards)
        {
            if (c.card) c.card.anchoredPosition = c.origin;
            if (c.rim) c.rim.gameObject.SetActive(false);
        }
        cards.Clear();
    }

    internal void Launch(float t,int damage)
    {
        if (!charging)
        {
            charging = true;
            ClearHighlights();
            accent = attack ? Amber : Ice;
            Paint(damage);
            banner.gameObject.SetActive(false);
            guard.gameObject.SetActive(damage == 0);
        }
        meter.localScale = Vector3.one*(1f+.12f*(1-t));
        for (int i=0;i<sparks.Length;i++)
        {
            float u = Mathf.Clamp01(t*1.14f-i*.012f);
            Vector2 p = Vector2.Lerp(source,destination,u);
            p.y -= (110+i%5*14)*Mathf.Sin(Mathf.PI*u);
            Spark(i,p,1-i*.031f);
        }
    }

    internal void Hit(int damage,int hp,int drained)
    {
        if (!charging) Launch(1,damage);
        banner.localScale = Vector3.one;
        blocked = damage == 0;
        fatal = damage >= hp && !blocked;
        if (combo >= 2 || (!attack && gm.currentBet > damage))
        {
            banner.gameObject.SetActive(true);
            badge.gameObject.SetActive(false);
            title.rectTransform.anchoredPosition = Vector2.zero;
            title.alignment = TextAlignmentOptions.Center;
            title.text = !attack && gm.currentBet > damage
                ? $"ĐÃ CHẶN  {gm.currentBet-damage} DMG" : $"{combo} BUFF LIÊN TIẾP";
            amount.text = order.text = "";
        }
        accent = blocked ? Ice : attack ? Amber : Red;
        meter.gameObject.SetActive(false);
        flash.gameObject.SetActive(true);
        popup.gameObject.SetActive(true);
        popup.text = blocked ? "BLOCKED!" : "-"+damage;
        popup.color = accent;
        if (!attack && drained>0 && gm.enemy.portraitImage)
        {
            heal.gameObject.SetActive(true);
            heal.text = "+"+drained+" HP";
            heal.rectTransform.anchoredPosition = Inside(At(gm.enemy.portraitImage.transform),185);
        }
    }

    internal void AfterHit(float t)
    {
        float left = 1-t;
        visibility.alpha = Mathf.Clamp01(left*4f);
        if (portrait && CombatSettings.Shake && !blocked)
            portrait.anchoredPosition = portraitOrigin+Vector2.right*(Mathf.Sin(t*31)*21*left*left);
        popup.rectTransform.anchoredPosition = Inside(destination,205)+Vector2.up*(94*t-35);
        popup.rectTransform.localScale = Vector3.one*(1+.24f*Mathf.Sin(Mathf.Min(1,3*t)*Mathf.PI));
        flash.GetComponent<Image>().color = new Color(accent.r,accent.g,accent.b,.62f*left*left*left);
        for (int i=0;i<sparks.Length;i++)
        {
            float angle = i*2.4f;
            var dir = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            float radius = (fatal ? 1.55f : 1f)*(80+13*i);
            sparks[i].localScale = Vector3.one*(fatal ? 1.75f : 1);
            Spark(i,destination+dir*(1-left*left)*radius+Vector2.down*(fatal ? 210*t*t : 0),left);
        }
    }

    internal void Reset()
    {
        if (!root) return;
        ClearHighlights();
        if (portrait) portrait.anchoredPosition = portraitOrigin;
        foreach (var spark in sparks) spark.localScale = Vector3.one;
        guard.localScale = banner.localScale = meter.localScale = Vector3.one;
        root.gameObject.SetActive(false);
    }

    internal void Pulse(Transform target,Sprite sprite)
    {
        if (!target) return;
        var obj = Art(root.parent,sprite,0,0,92,92);
        obj.position = target.position;
        obj.DOAnchorPosY(obj.anchoredPosition.y+120,.65f).SetEase(Ease.OutQuad);
        obj.GetComponent<Image>().DOFade(0,.3f).SetDelay(.35f);
        Object.Destroy(obj.gameObject,.7f);
    }

    internal void Reward(RuntimeBuff buff,string value,bool hp) =>
        Reward(buff.data.icon,buff.data.buffName,value,hp,buff.data is Buff_Interest ? 670 : -670);

    internal void Reward(Sprite icon,string title,string value,bool hp,int x=-670)
    {
        var row = Frame(root.parent,"Reward",x,hp?0:140,520,114);
        Art(row,icon,-198,0,90,90);
        view.Label(row,title,46,-21,385,48,31);
        view.Label(row,value,46,23,370,50,35,hp ? "#83FFC1" : Gold);
        row.DOAnchorPosY(hp?128:-12,.7f).SetEase(Ease.OutCubic);
        row.gameObject.AddComponent<CanvasGroup>().DOFade(0,.25f).SetDelay(.7f);
        Object.Destroy(row.gameObject,1f);
    }
}
