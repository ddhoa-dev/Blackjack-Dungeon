using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

[System.Serializable]
public sealed class BuffTheme
{
    public Sprite window, knight, portrait, slot, close, leather, banner;
}

// All dimensions use the Canvas Scaler reference resolution.
internal sealed class BuffView
{
    internal const string Gold = "#D4B18A", Ink = "#1F1B22", Cream = "#F1E5D2";
    internal static readonly string[] Rank = { "", "I", "II", "III" };
    internal static readonly string[] Metal = { "", "#CA8751", "#BBC7D5", "#F4C65D" };
    private readonly TMP_FontAsset font;
    internal readonly BuffTheme Theme;
    internal BuffView(TMP_FontAsset font, BuffTheme theme)
    {
        this.font = font;
        Theme = theme ?? new BuffTheme();
    }

    internal static RectTransform Art(Transform parent, Sprite sprite, float x, float y, float w, float h,
        string tint = "#FFFFFF")
    {
        var r = Box(parent, sprite ? sprite.name : "Decoration",x,y,w,h,sprite ? tint : "#00000000");
        r.GetComponent<Image>().sprite = sprite;
        return r;
    }

    internal static Color Tint(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    internal static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false);
        r.sizeDelta = new Vector2(w,h);
        r.anchoredPosition = new Vector2(x,-y);
        return r;
    }

    internal static RectTransform Box(Transform parent, string name, float x, float y, float w, float h, string hex)
    {
        var r = Rect(parent,name,x,y,w,h);
        var image = r.gameObject.AddComponent<Image>();
        image.color = Tint(hex);
        image.raycastTarget = false;
        return r;
    }

    internal static RectTransform Frame(Transform parent, string name, float x, float y, float w, float h)
    {
        var r = Box(parent,name,x,y,w,h,"#846347");
        Box(r,"Inset",0,0,w-6,h-6,Ink);
        return r;
    }

    internal TextMeshProUGUI Label(Transform parent, string value, float x, float y, float w, float h,
        float size, string color = Cream, bool left = false)
    {
        var t = Rect(parent,"Label",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.raycastTarget = false;
        t.color = Tint(color);
        t.alignment = left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
        t.enableAutoSizing = true;
        t.fontSizeMin = size * .68f;
        t.fontSizeMax = size;
        t.text = value;
        return t;
    }

    internal static void Button(RectTransform r, UnityAction click)
    {
        var img = r.GetComponent<Image>();
        img.raycastTarget = true;
        var b = r.GetComponent<Button>() ?? r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(click);
        if (!r.GetComponent<ButtonSfx>()) r.gameObject.AddComponent<ButtonSfx>();
    }

    internal BuffIconUI Icon(Transform parent, RuntimeBuff buff, float x, float y, float size, UnityAction click)
    {
        string metal = Metal[buff.level];
        var r = Box(parent,buff.data.buffName,x,y,size,size,metal);
        if (buff.level == BuffData.MaxLevel)
        {
            var glow = r.gameObject.AddComponent<Outline>();
            glow.effectColor = Tint("#FFD56066");
            glow.effectDistance = new Vector2(4,4);
        }
        Button(r,click);
        Box(r,"Slot",0,0,size-7,size-7,"#302331");
        var art = Box(r,"Icon",0,0,size-12,size-12,"#FFFFFF").GetComponent<Image>();
        art.sprite = buff.data.icon;
        art.preserveAspect = true;
        Art(r,Theme.slot,0,0,size-4,size-4);
        var badge = Box(r,"Rank",size/2-14,size/2-10,40,32,metal);
        Label(badge,"<b>"+Rank[buff.level]+"</b>",0,0,39,32,24,Ink);
        return r.gameObject.AddComponent<BuffIconUI>();
    }

    internal static string Description(RuntimeBuff buff, int level) =>
        buff.data.GetDescription(level).Trim().Replace("color=red","color=#FF9080")
            .Replace("color=green","color=#83E995").Replace("color=grey","color=#CBBCCC");

    internal static string Category(BuffData data) => data switch
    {
        Buff_EliteHunter or Buff_Interest => "Kinh tế",
        Buff_WellPrepared or Buff_Overheal => "Hồi phục",
        Buff_Defense or Buff_Thorns => "Phòng thủ",
        Buff_StatModifier => "Chỉ số",
        _ => "Tấn công"
    };
}
