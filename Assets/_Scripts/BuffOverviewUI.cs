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
    private readonly Action close;
    private RectTransform page, detail, marker;
    private EventSystem events;
    private bool navigation;
    private GameObject previousFocus;
    private int index;
    private const int PageSize = 16;
    internal bool Visible => shade.gameObject.activeSelf;

    internal BuffOverviewUI(Transform parent, BuffView view, List<RuntimeBuff> buffs, Action close)
    {
        this.view = view;
        this.buffs = buffs;
        this.close = close;
        shade = Box(parent,"Buff overview",0,0,0,0,"#080411AD");
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
        panel = Frame(shade,"Journal",0,0,1660,980);
        shade.gameObject.SetActive(false);
    }

    internal void Fit(Vector2 size) =>
        panel.localScale = Vector3.one * Mathf.Min(1f, size.x/1760, size.y/1080);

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
        index = selected == null ? Mathf.Clamp(index,0,Mathf.Max(0,buffs.Count-1)) : buffs.IndexOf(selected);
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

    private void Control(string caption, float x, float y, Action action)
    {
        var r = Frame(page,caption,x,y,84,68);
        view.Label(r,caption,0,0,76,60,36,Gold);
        Button(r,() => action());
    }

    private void BuildPage()
    {
        Clear(page);
        page = Rect(panel,"Collection",0,0,1660,980);
        view.Label(page,"<b>BUFF ĐANG SỞ HỮU</b>   <color=#F1E5D2>"+buffs.Count+"</color>",-85,-406,1340,80,47,Gold,true);
        Control("X",738,-410,close);
        Box(page,"Rule",0,-338,1510,2,"#9F704C");
        view.Label(page,"B   /   ESC     Đóng bảng",0,434,900,54,29,"#D6BEA6");
        if (buffs.Count == 0)
        {
            view.Label(page,"Chưa có Buff nào.\nBuff nhận được trong lượt chơi này sẽ xuất hiện tại đây.",0,0,1300,200,40);
            return;
        }
        int first = index / PageSize * PageSize;
        marker = Box(page,"Selection",0,0,153,153,Gold);
        for (int i = first; i < Mathf.Min(first+PageSize,buffs.Count); i++)
        {
            int slot = i;
            var pos = Position(i);
            view.Icon(page,buffs[i],pos.x,pos.y,130,() => Select(slot));
        }
        if (first > 0) Control("<",-670,351,() => { index = first-PageSize; BuildPage(); });
        if (first+PageSize < buffs.Count) Control(">",-192,351,() => { index = first+PageSize; BuildPage(); });
        view.Label(page,$"{first+1} - {Mathf.Min(first+PageSize,buffs.Count)}  /  {buffs.Count}",-430,350,360,60,29);
        Select(index);
    }

    private static Vector2 Position(int i) => new Vector2(-680+i%4*165,-223+i%PageSize/4*165);

    private void Select(int slot)
    {
        index = slot;
        Vector2 pos = Position(slot);
        marker.anchoredPosition = new Vector2(pos.x,-pos.y);
        Clear(detail);
        detail = Rect(page,"Details",325,20,880,700);
        var buff = buffs[slot];
        view.Label(detail,"<b>"+buff.data.buffName+"</b>",0,-282,860,80,49,Gold,true);
        string rank = buff.level == BuffData.MaxLevel ? "Cấp tối đa" : "Cấp "+Rank[buff.level];
        view.Label(detail,Category(buff.data)+"     /     "+rank,0,-208,860,54,32,Metal[buff.level],true);
        for (int level=1; level<=BuffData.MaxLevel; level++)
        {
            bool current = level == buff.level;
            var row = Box(detail,"Level "+level,0,-85+(level-1)*178,870,166,current ? "#493329" : "#302331");
            Box(row,"Accent",-432,0,6,166,current ? Gold : "#67505A");
            string state = current ? "Đang dùng" : level < buff.level ? "Đã mở" : "Chưa mở";
            view.Label(row,"<b>"+Rank[level]+"</b>     "+state,0,-51,810,45,29,current ? Gold : Cream,true);
            view.Label(row,Description(buff,level),0,21,810,102,32,Cream,true);
        }
    }
}
