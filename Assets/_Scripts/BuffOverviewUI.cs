using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using static BuffView;

internal sealed class BuffOverviewUI
{
    private readonly BuffView view;
    private readonly RectTransform shade, panel;
    private readonly List<RuntimeBuff> buffs;
    private RectTransform page, detail, marker;
    private EventSystem events;
    private bool navigation;
    private GameObject previousFocus;
    private int index;
    private const int PageSize = 12;
    internal bool Visible => shade.gameObject.activeSelf;

    internal BuffOverviewUI(Transform parent, BuffView view, List<RuntimeBuff> buffs, Action close, HeroData hero)
    {
        this.view = view;
        this.buffs = buffs;
        shade = Box(parent,"Hero overview",0,0,0,0,"#080411BA");
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
        panel = Frame(shade,"Journal",0,0,1840,1160);
        var theme = view.Theme;
        Art(panel,theme.window,0,0,1840,1160);
        Box(panel,"Inner shadow",0,0,1746,1074,"#100C18AC");
        Art(panel,theme.leather,0,0,1742,1070,"#FFFFFF92");
        Art(panel,theme.knight,-752,419,240,240);
        Art(panel,theme.knight,752,419,240,240).localScale = new Vector3(-1,1,1);
        Art(panel,theme.banner,0,-481,850,98);
        view.Label(panel,"<b>HỒ SƠ ANH HÙNG</b>",0,-481,680,72,44,Cream);
        var exit = theme.close ? Art(panel,theme.close,815,-484,85,85) : Frame(panel,"Close",815,-484,85,85);
        if (!theme.close) view.Label(exit,"X",0,0,70,64,36);
        Button(exit,() => close());
        DrawHero(hero);
        Box(panel,"Divider",0,-193,1610,2,"#AF855E");
        view.Label(panel,"[B]   /   [ESC]     Đóng hồ sơ",0,490,800,58,29,"#D6BEA6");
        shade.gameObject.SetActive(false);
    }

    private void DrawHero(HeroData hero)
    {
        var portrait = Frame(panel,"Portrait",-700,-315,184,184);
        if (hero && hero.portrait)
            Art(portrait,hero.portrait,0,0,178,178).GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
        else view.Label(portrait,"?",0,0,100,100,66,Gold);
        Art(portrait,view.Theme.portrait,0,0,188,188);
        string name = hero ? hero.heroName : "Chưa chọn Hero";
        string skill = hero && !string.IsNullOrWhiteSpace(hero.description)
            ? hero.description : "Chưa có thông tin kỹ năng.";
        view.Label(panel,"<b>"+name+"</b>",-388,-315,360,100,52,Cream,true);
        Box(panel,"Divider",-186,-315,2,150,"#886344");
        view.Label(panel,"<b>KỸ NĂNG NỘI TẠI</b>",325,-378,950,52,29,"#DDB57F",true);
        view.Label(panel,skill,325,-294,950,123,34,Cream,true);
    }

    internal void Fit(Vector2 size) =>
        panel.localScale = Vector3.one * Mathf.Min(1f, size.x/1930, size.y/1240);

    internal void Open(RuntimeBuff selected)
    {
        if (!Visible)
        {
            shade.gameObject.SetActive(true);
            events = EventSystem.current;
            if (events)
            {
                previousFocus = events.currentSelectedGameObject;
                navigation = events.sendNavigationEvents;
                events.SetSelectedGameObject(null);
                events.sendNavigationEvents = false;
            }
        }
        index = Mathf.Clamp(selected == null ? index : buffs.IndexOf(selected),0,Mathf.Max(0,buffs.Count-1));
        BuildPage();
    }

    internal void Hide()
    {
        if (!Visible) return;
        shade.gameObject.SetActive(false);
        if (events)
        {
            events.sendNavigationEvents = navigation;
            if (previousFocus && previousFocus.activeInHierarchy) events.SetSelectedGameObject(previousFocus);
        }
    }

    private static void Clear(RectTransform target)
    {
        if (!target) return;
        target.gameObject.SetActive(false);
        UnityEngine.Object.Destroy(target.gameObject);
    }

    private void Control(string caption, float x, int first)
    {
        var r = Frame(page,caption,x,403,78,62);
        view.Label(r,caption,0,0,76,60,36,Gold);
        Button(r,() => { index = first; BuildPage(); });
    }

    private void BuildPage()
    {
        Clear(page);
        page = Rect(panel,"Collection",0,0,1840,1160);
        if (buffs.Count == 0)
        {
            view.Label(page,"<b>Chưa có Buff</b>",0,50,1200,80,48,Gold);
            view.Label(page,"Khi nhận Buff, bạn có thể xem hiệu ứng từng cấp tại đây.",0,134,1260,110,34);
            return;
        }
        view.Label(page,$"<b>BUFF ĐANG SỞ HỮU</b>   ({buffs.Count})",-468,-118,660,75,37,Gold);
        int first = index / PageSize * PageSize;
        marker = Box(page,"Selection",0,0,146,146,Gold);
        for (int i = first; i < Mathf.Min(first+PageSize,buffs.Count); i++)
        {
            int slot = i;
            var pos = Position(i);
            view.Icon(page,buffs[i],pos.x,pos.y,122,() => Select(slot));
        }
        if (first > 0) Control("<",-566,first-PageSize);
        if (first+PageSize < buffs.Count) Control(">",-250,first+PageSize);
        if (buffs.Count > PageSize)
            view.Label(page,$"{first/PageSize+1} / {(buffs.Count+PageSize-1)/PageSize}",-408,403,200,55,29);
        Select(index);
    }

    private static Vector2 Position(int i) => new Vector2(-708+i%4*160,10+i%PageSize/4*154);

    private void Select(int slot)
    {
        index = slot;
        Vector2 pos = Position(slot);
        marker.anchoredPosition = new Vector2(pos.x,-pos.y);
        Clear(detail);
        detail = Rect(page,"Details",329,0,930,650);
        var buff = buffs[slot];
        view.Label(detail,"<b>"+buff.data.buffName+"</b>",-117,-119,670,82,43,Cream,true);
        view.Label(detail,Category(buff.data),330,-119,238,70,29,Cream);
        for (int level=1; level<=BuffData.MaxLevel; level++)
        {
            bool active = level == buff.level;
            var row = Box(detail,"Level "+level,0,5+(level-1)*175,922,160,active ? "#654223" : "#171421D8");
            Box(row,"Accent",-458,0,6,160,active ? Gold : "#6B5546");
            string state = active ? (level == BuffData.MaxLevel ? "Đang dùng · Tối đa" : "Đang dùng")
                : level < buff.level ? "Đã mở" : "Chưa mở";
            view.Label(row,"<b>Cấp "+Rank[level]+"</b>     "+state,0,-48,862,43,29,active ? Gold : Cream,true);
            view.Label(row,Description(buff,level),0,22,862,103,32,Cream,true);
        }
    }
}
