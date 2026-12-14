using TMPro;
using UnityEngine;
using static BuffView;

public sealed class BuffHUD : MonoBehaviour
{
    private static BuffHUD current;
    private GameManager gm;
    private RoundController round;
    private BuffView view;
    private BuffOverviewUI overview;
    private RectTransform root, strip, launcher, tip;
    private TextMeshProUGUI count;
    private const int Capacity = 7;

    internal static void Attach(GameManager game, Canvas canvas, RoundController controller)
    {
        var r = Rect(canvas.transform,"Buff HUD",0,0,0,0);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        var hud = r.gameObject.AddComponent<BuffHUD>();
        hud.Init(game,controller,r);
    }

    private void Init(GameManager game, RoundController controller, RectTransform rect)
    {
        current = this;
        gm = game;
        round = controller;
        root = rect;
        view = new BuffView(gm.levelText.font);
        launcher = Frame(root,"Buffs [B]",0,0,174,108);
        Button(launcher,() => Open(null));
        var scroll = Box(launcher,"Scroll",-47,0,44,60,"#E8C180");
        foreach (int y in new[] {-30,30})
            Box(scroll,"Roll",0,y,56,9,"#AF7344");
        foreach (int y in new[] {-12,0,12})
            Box(scroll,"Script",0,y,26,4,"#815332");
        view.Label(launcher,"<b>BUFF</b>",27,-18,100,48,29,Gold);
        count = view.Label(launcher,"",27,21,102,42,27);
        overview = new BuffOverviewUI(root,view,gm.player.activeBuffs,Close);
        gm.player.BuffChanged += Refresh;
        Refresh(null);
    }

    private void OnDestroy()
    {
        if (gm && gm.player) gm.player.BuffChanged -= Refresh;
        if (current == this) current = null;
    }

    private void OnDisable()
    {
        if (overview != null && overview.Visible) Close();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (!root || !strip) return;
        var size = root.rect.size;
        launcher.anchoredPosition = new Vector2(Mathf.Max(-1190,105-size.x/2),-295);
        strip.anchoredPosition = new Vector2(Mathf.Max(-875,20-size.x/2),Mathf.Min(620,size.y/2-62));
        overview.Fit(size);
        HideTip();
    }

    private bool CanOpen()
    {
        if (Time.timeScale <= 0) return false;
        return round.CanInspectBuffs || (gm.buffSelectionPanel && gm.buffSelectionPanel.activeInHierarchy)
            || (gm.shopManager && gm.shopManager.shopPanel && gm.shopManager.shopPanel.activeInHierarchy)
            || (gm.gameOverPanel && gm.gameOverPanel.activeInHierarchy);
    }

    private void Update()
    {
        bool available = CanOpen();
        bool inventory = gm.inventoryUI && gm.inventoryUI.inventoryPanel && gm.inventoryUI.inventoryPanel.activeInHierarchy;
        bool show = available && !inventory && !overview.Visible;
        if (launcher.gameObject.activeSelf != show) launcher.gameObject.SetActive(show);
        bool showStrip = !overview.Visible && !inventory && Time.timeScale > 0 && (available || round.IsDealerTurn);
        if (strip.gameObject.activeSelf != showStrip)
        {
            strip.gameObject.SetActive(showStrip);
            HideTip();
        }
        if (!available && tip) HideTip();
        if (!available && overview.Visible) Close();
        if (!Input.GetKeyDown(KeyCode.B)) return;
        if (overview.Visible) Close();
        else if (available) Open(null);
    }

    private void Open(RuntimeBuff selected)
    {
        if (!CanOpen()) return;
        HideTip();
        if (TooltipSystem.current) TooltipSystem.current.Hide();
        root.SetAsLastSibling();
        overview.Open(selected);
    }

    internal static bool CloseIfOpen()
    {
        if (!current || !current.overview.Visible) return false;
        current.Close();
        return true;
    }

    private void Close()
    {
        overview.Hide();
        HideTip();
    }

    private void Refresh(RuntimeBuff changed)
    {
        if (strip)
        {
            strip.gameObject.SetActive(false);
            Destroy(strip.gameObject);
        }
        strip = Rect(root,"Owned buffs",0,0,0,0);
        strip.SetAsFirstSibling();
        OnRectTransformDimensionsChange();
        var buffs = gm.player.activeBuffs;
        count.text = buffs.Count + "  [B]";
        int visible = buffs.Count > Capacity ? Capacity-1 : buffs.Count;
        for (int i=0; i<visible; i++)
        {
            var buff = buffs[i];
            var icon = view.Icon(strip,buff,40+i*92,0,80,() => Open(buff));
            icon.ShowTip = () => ShowTip(buff,(RectTransform)icon.transform);
            icon.HideTip = HideTip;
            if (buff == changed) icon.Pulse(buff.level > 1);
        }
        if (buffs.Count > visible)
        {
            var more = Frame(strip,"More",40+visible*92,0,80,80);
            view.Label(more,"+"+(buffs.Count-visible),0,0,76,68,32,Gold);
            Button(more,() => Open(buffs[visible]));
            if (changed != null && buffs.IndexOf(changed) >= visible)
                more.gameObject.AddComponent<BuffIconUI>().Pulse(changed.level > 1);
        }
        if (overview.Visible) overview.Open(changed);
    }

    private void ShowTip(RuntimeBuff buff, RectTransform icon)
    {
        if (overview.Visible || !CanOpen()) return;
        HideTip();
        Vector2 p = strip.anchoredPosition + icon.anchoredPosition;
        float limit = Mathf.Max(0,root.rect.width/2-350);
        float y = Mathf.Max(224-root.rect.height/2,p.y-282);
        tip = Frame(root,"Buff tooltip",Mathf.Clamp(p.x,-limit,limit),-y,660,430);
        view.Label(tip,"<b>"+buff.data.buffName+"</b>",0,-164,600,64,39,Gold,true);
        view.Label(tip,Category(buff.data)+"    /    Cấp "+Rank[buff.level],0,-109,600,44,29,Cream,true);
        view.Label(tip,Description(buff,buff.level),0,-24,600,120,31,Cream,true);
        Box(tip,"Rule",0,46,600,2,"#986849");
        bool max = buff.level == BuffData.MaxLevel;
        view.Label(tip,max ? "Đã đạt cấp tối đa" : "Cấp tiếp theo",0,77,600,42,28,Gold,true);
        view.Label(tip,max ? "Nhấn để xem tất cả Buff" : Description(buff,buff.level+1),0,148,600,104,28,Cream,true);
    }

    private void HideTip()
    {
        if (!tip) return;
        tip.gameObject.SetActive(false);
        Destroy(tip.gameObject);
        tip = null;
    }
}
