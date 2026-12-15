using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BuffView;

public sealed class CombatHUD : MonoBehaviour
{
    private GameManager gm;
    private HealthMeter hero, enemy;
    private TextMeshProUGUI slots;
    private int count = -1, capacity = -1, level = -1;
    private RectTransform left, right, bag;

    internal static void Attach(GameManager game, Canvas canvas)
    {
        var root = Rect(canvas.transform, "Combat HUD", 0, 0, 0, 0);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.SetSiblingIndex(game.levelText.transform.GetSiblingIndex());
        root.gameObject.AddComponent<CombatHUD>().Build(game, root);
    }

    private void Build(GameManager game, RectTransform root)
    {
        gm = game;
        var view = new BuffView(gm.levelText.font, gm.buffTheme);
        left = Corner(root, "Hero", 0);
        right = Corner(root, "Enemy", 1);
        Face(left, gm.heroPortraitUI, gm.heroFrame);
        Face(right, gm.enemy.portraitImage, gm.enemyFrame);
        hero = new HealthMeter(left, gm.player, "#218161");
        enemy = new HealthMeter(right, gm.enemy, "#A33240");
        Place(gm.scoreText, left, 0, 492, 350, 66, 45);
        Place(gm.enemyScoreText, right, 0, 492, 350, 66, 45);

        var purse = Frame(left, "Gold", 0, 344, 324, 64);
        Art(purse, gm.coinIcon, -123, 0, 51, 51);
        Place(gm.player.goldText, purse, 29, 0, 235, 55, 42);
        gm.player.goldText.color = Tint(Cream);
        var namePlate = Frame(right, "Enemy name", 0, 344, 324, 64);
        Place(gm.enemy.nameText, namePlate, 0, 0, 306, 54, 36);
        gm.enemy.nameText.color = Tint(Cream);

        var damage = Rect(root, "Damage", 0, 68, 420, 102);
        damage.anchorMin = damage.anchorMax = new Vector2(.5f, 1);
        Plate(damage, view.Theme, 420, 102);
        Art(damage, gm.attackIcon, -150, 0, 68, 68);
        Place(gm.betAmountText, damage, 38, 0, 291, 80, 53);
        gm.betAmountText.color = Tint(Cream);

        var stage = Rect(right, "Dungeon level", -362, 95, 364, 150);
        Plate(stage, view.Theme, 364, 150);
        Place(gm.levelText, stage, 0, 0, 327, 128, 41);
        gm.scoreText.color = gm.enemyScoreText.color = Tint(Cream);
        gm.levelText.color = Tint(Cream);
        gm.notificationText.color = Tint(Cream);
        Place(gm.notificationText, root, 0, 202, 900, 115, 46);
        gm.notificationText.rectTransform.anchorMin = gm.notificationText.rectTransform.anchorMax = new Vector2(.5f, 1);

        if (gm.inventoryUI && gm.inventoryUI.backpackButton)
        {
            bag = (RectTransform)gm.inventoryUI.backpackButton.transform;
            bag.pivot = new Vector2(.5f, .5f);
            bag.anchorMin = bag.anchorMax = new Vector2(0, .5f);
            var badge = Frame(bag, "Inventory slots", 0, 106, 132, 58);
            slots = view.Label(badge, "", 0, 0, 122, 50, 31, Cream);
        }
        OnRectTransformDimensionsChange();
        LateUpdate();
    }

    private static RectTransform Corner(RectTransform root, string title, int side)
    {
        var corner = Rect(root, title, 0, 0, 0, 0);
        corner.anchorMin = corner.anchorMax = new Vector2(side, 1);
        return corner;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (!left || !right) return;
        var size = ((RectTransform)transform).rect.size;
        float scale = Mathf.Min(1, size.y / 1340, size.x / 2250);
        left.localScale = right.localScale = Vector3.one * scale;
        left.anchoredPosition = Vector2.right * (190 * scale);
        right.anchoredPosition = -left.anchoredPosition;
        if (bag)
            bag.anchoredPosition = new Vector2(Mathf.Clamp(size.x / 2 - 1090, 138, 190), -15);
    }

    private static void Face(RectTransform parent, Image face, RectTransform frame)
    {
        Layout(face.rectTransform, parent, 0, 162, 282, 282);
        Layout(frame, parent, 0, 162, 292, 292);
        // The enemy tooltip lives on its RawImage frame. Hero clicks go through to the portrait.
        frame.GetComponent<Graphic>().raycastTarget = frame.GetComponent<TooltipTrigger>() != null;
    }

    private static void Plate(RectTransform parent, BuffTheme theme, float w, float h)
    {
        Box(parent, "Shadow", 0, 4, w, h, "#100D18AA");
        Box(parent, "Iron", 0, 0, w, h, "#191621");
        Art(parent, theme.leather, 0, 0, w-10, h-10, "#9887A2B0");
        Art(parent, theme.banner, 0, 0, w, h);
    }

    private static void Layout(RectTransform rect, Transform parent, float x, float y, float w, float h)
    {
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, -y);
    }

    private static void Place(TextMeshProUGUI text, Transform parent, float x, float y, float w, float h, float size)
    {
        Layout(text.rectTransform, parent, x, y, w, h);
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.Center;
        text.margin = Vector4.zero;
        text.enableAutoSizing = true;
        text.fontSizeMin = size * .52f;
        text.fontSizeMax = size;
        text.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private RectTransform reserve, reserveFill;
    private TextMeshProUGUI reserveText;
    private int lastStored = -1, lastTier, lastBet, lastEnemyMax;

    private void SyncOverheal()
    {
        var buff = gm.player.OverhealBuff;
        if (buff == null) return;
        if (!reserve)
        {
            reserve = Frame(left, "Thừa Sinh Lực", 0, 478, 324, 48);
            reserveFill = Box(reserve, "Reserve", -155, 0, 310, 34, "#22665F");
            reserveFill.pivot = new Vector2(0, .5f);
            reserveFill.localScale = new Vector3(0, 1, 1);
            Art(reserve, buff.data.icon, -133, 0, 34, 34, "#90FFE9");
            var view = new BuffView(gm.levelText.font, gm.buffTheme);
            reserveText = view.Label(reserve, "", 19, 0, 265, 40, 26, "#CBFFF0");
            gm.scoreText.rectTransform.anchoredPosition = new Vector2(0, -537);
        }
        int stored = gm.player.StoredTenths;
        int tier = buff.level;
        int max = gm.enemy.maxHP;
        if (stored == lastStored && tier == lastTier && lastBet == gm.currentBet && lastEnemyMax == max) return;
        int cap = Buff_Overheal.Capacity(tier);
        int bonus = Buff_Overheal.Damage(gm.player.Spendable(gm.currentBet), tier, max);
        reserveText.text = $"{stored / 10f:0.#}/{cap}" + (bonus > 0 ? $"   +{bonus} DMG" : "");
        if (lastStored != stored || lastTier != tier)
        {
            reserveFill.DOKill();
            reserveFill.DOScaleX(stored / (10f * cap), .28f / CombatSettings.Speed)
                .SetEase(Ease.OutCubic).SetLink(reserveFill.gameObject);
        }
        lastStored = stored;
        lastTier = tier;
        lastBet = gm.currentBet;
        lastEnemyMax = max;
    }

    private TextMeshProUGUI rageLabel;
    private double lastFactor = -1;
    private void SyncBerserker()
    {
        var buff = gm.player.activeBuffs.Find(b => b.data is Buff_Berserker);
        if (buff == null) return;
        double factor = gm.Modifiers.BetLocked ? gm.Modifiers.BerserkerFactor
            : Buff_Berserker.Factor(gm.player, buff.level);
        if (lastFactor == factor) return;
        lastFactor = factor;
        if (!rageLabel)
        {
            var tag = Frame(gm.betAmountText.transform.parent, "Cuồng Nộ", -370, 0, 290, 76);
            Art(tag, buff.data.icon, -106, 0, 52, 52);
            rageLabel = new BuffView(gm.levelText.font, gm.buffTheme)
                .Label(tag, "", 29, 0, 216, 60, 28, "#FFAD94");
        }
        rageLabel.transform.parent.gameObject.SetActive(factor > 1);
        rageLabel.text = $"Cuồng Nộ ×{factor:0.##}";
        hero.ShowRage(factor, buff.level);
    }

    private void LateUpdate()
    {
        SyncBerserker();
        SyncOverheal();
        hero.Sync(level < 0);
        enemy.Sync(level != gm.currentLevel);
        level = gm.currentLevel;
        if (!slots || (count == gm.player.inventory.Count && capacity == gm.player.maxInventorySlots)) return;
        count = gm.player.inventory.Count;
        capacity = gm.player.maxInventorySlots;
        slots.text = $"{count}/{capacity}";
        slots.color = Tint(count >= capacity ? "#FF9676" : Cream);
    }

    private sealed class HealthMeter
    {
        private readonly CharacterBase owner;
        private readonly RectTransform fill, trail;
        private readonly Image rim;
        private Tween pulse;

        internal void ShowRage(double factor, int tier)
        {
            pulse?.Kill();
            double lost = (factor - 1) / Buff_Berserker.PercentPerPoint(tier);
            rim.color = Tint(factor <= 1 ? "#846347" : lost < .2 ? "#D98244" : "#CF4133");
            if (lost >= .4)
                pulse = rim.DOColor(Tint("#FF9970"), .65f).SetLoops(-1, LoopType.Yoyo).SetLink(rim.gameObject);
        }
        private int hp = -1, max = -1;

        internal HealthMeter(Transform parent, CharacterBase character, string color)
        {
            owner = character;
            var bar = Frame(parent, "Health", 0, 416, 324, 64);
            rim = bar.GetComponent<Image>();
            trail = Strip(bar, "Damage", "#CD823A");
            fill = Strip(bar, "Health", color);
            Box(bar, "Highlight", 0, -24, 310, 2, "#FFFFFF40");
            Place(owner.hpText, bar, 0, 0, 296, 52, 36);
            owner.hpText.outlineColor = new Color32(24, 12, 25, 255);
            owner.hpText.outlineWidth = .18f;
        }

        private static RectTransform Strip(Transform bar, string title, string color)
        {
            var strip = Box(bar, title, -155, 0, 310, 50, color);
            strip.pivot = new Vector2(0, .5f);
            return strip;
        }

        internal void Sync(bool reset)
        {
            if (!reset && hp == owner.CurrentHP && max == owner.maxHP) return;
            reset |= max <= 0;
            hp = owner.CurrentHP;
            max = owner.maxHP;
            float ratio = Mathf.Clamp01((float)hp / Mathf.Max(1, max));
            fill.DOKill();
            trail.DOKill();
            if (reset || ratio >= fill.localScale.x) trail.localScale = new Vector3(reset ? ratio : 0, 1, 1);
            else
            {
                trail.localScale = new Vector3(Mathf.Max(trail.localScale.x, fill.localScale.x), 1, 1);
                trail.DOScaleX(ratio, .42f / CombatSettings.Speed).SetEase(Ease.OutCubic).SetLink(trail.gameObject);
            }
            if (reset) fill.localScale = trail.localScale;
            else fill.DOScaleX(ratio, .19f / CombatSettings.Speed).SetEase(Ease.OutQuad).SetLink(fill.gameObject);
        }
    }
}
