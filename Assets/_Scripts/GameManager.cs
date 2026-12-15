using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("Modules Quản Lý")]
    public DeckManager playerDeck;
    public DeckManager enemyDeck;
    public CharacterBase player;
    public CharacterBase enemy;

    [Header("Elite States")]
    public bool hasSlimeRevived = false;
    public int poisonStacks = 0;

    [Header("Shop System")]
    public ShopManager shopManager;
    public InventoryUI inventoryUI;

    [Header("UI Game Over")]
    public GameObject gameOverPanel;
    public TextMeshProUGUI endTitleText;

    [Header("Cấu hình Bài")]
    public GameObject cardPrefab;
    public Sprite cardBackSprite;

    [Header("Cấu hình Quái Vật")]
    public EnemyData normalEnemyData;
    public List<EnemyData> eliteEnemiesList;
    public TextMeshProUGUI enemyAbilityText;

    [Header("UI Intro")]
    public BattleIntroUI battleIntroUI;

    [Header("Cấu hình Buff & Level")]
    public List<BuffData> allBuffsLibrary;
    public GameObject buffCardPrefab;
    public GameObject buffSelectionPanel;
    public Transform buffContainer;
    public Button buffRerollButton;
    public int levelsPerBuff = 2;

    [Header("Thưởng vàng theo màn")]
    [Min(1)] public int levelsPerGoldStep = 6;
    [Min(0)] public int maxGoldSteps = 8;
    [Min(0)] public int normalGoldBase = 30, eliteGoldBase = 70;
    [Min(0)] public int normalGoldStep = 1, eliteGoldStep = 4;

    [Header("Sudden Death Config")]
    public int currentBattleTurn = 0;
    public int turnLimitBeforeBurn = 5;
    public int burnDamageAmount = 50;

    [Header("UI Bàn Chơi")]
    public Transform playerHandArea;
    public Transform dealerHandArea;

    [Header("UI Thông Báo")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI enemyScoreText;
    public TextMeshProUGUI resultText;
    public TextMeshProUGUI betAmountText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI notificationText;
    public Image heroPortraitUI;
    public RectTransform heroFrame, enemyFrame;
    public Sprite attackIcon, coinIcon;
    public BuffTheme buffTheme = new BuffTheme();

    [Header("UI Nút Bấm & Panel")]
    public GameObject bettingPanel;
    public GameObject gameplayPanel;
    public Button hitButton;
    public Button standButton;
    public Button doubleButton;

    [Header("Nút chức năng Cược")]
    public Button dealButton;
    public Button clearButton;

    [Header("Danh sách nút Phỉnh")]
    public Button[] betButtons;
    public int[] betValues;

    [Header("UI Tooltip")]
    public TooltipTrigger enemyTooltipTrigger;

    [Header("Item System State")]
    public int tempScoreBonus = 0;
    public float tempDamageMultiplier = 1f;
    public int tempBlock = 0;
    public bool hasPlayerHit = false;

    [Header("Game State")]
    public bool isInstantWin = false;

    public List<CardData> playerHand = new List<CardData>();
    public List<CardData> dealerHand = new List<CardData>();

    public int currentBet = 0;
    public int currentLevel = 1;

    internal readonly RoundModifiers Modifiers = new RoundModifiers();
    internal CombatAnimationController Animation { get; private set; }
    private HeroData currentHero;
    private BattleUI ui;
    private RoundController round;
    private LevelManager levels;
    private BuffSelectionManager buffs;

    private void Start()
    {
        ui = new BattleUI(this);
        Animation = new CombatAnimationController(this);
        round = new RoundController(this, ui);
        buffs = new BuffSelectionManager(this);
        levels = new LevelManager(this, ui, round, buffs);

        if (GameDataHolder.Instance != null)
            currentHero = GameDataHolder.Instance.selectedHero;

        ui.ShowHero(currentHero);
        player.Initialize(currentHero != null ? currentHero.baseHP : -1);
        if (levelText && levelText.canvas)
        {
            var canvas = levelText.canvas.rootCanvas;
            CombatHUD.Attach(this, canvas);
            BuffHUD.Attach(this, canvas, round);
        }
        if (currentHero != null && currentHero.startingBuff != null)
            player.AddOrUpgradeBuff(currentHero.startingBuff);

        if (buffSelectionPanel) buffSelectionPanel.SetActive(false);
        Animation.Init();
        if (playerDeck) playerDeck.BeginRun(Resources.Load<ForgeConfig>("ForgeConfig"));
        levels.StartLevel();
    }

    // Các coroutine dùng vòng đời của GameManager và tuân theo Time.timeScale.
    internal void After(float seconds, System.Action callback)
    {
        StartCoroutine(RunAfter(seconds, callback));
    }

    private static System.Collections.IEnumerator RunAfter(float seconds, System.Action callback)
    {
        yield return new WaitForSeconds(seconds);
        callback();
    }

    // Giữ nguyên các entry point cho UnityEvent, Buff, Item và EnemyAbility.
    public HeroData GetCurrentHero() => currentHero;
    public int GetCurrentBet() => currentBet;
    public int CalculateScore(List<CardData> hand) => round.CalculateScore(hand);
    public void OnChipSelected(int amount) => round.AddChip(amount);
    public void OnClearBetPressed() => round.ClearBet();
    public void OnDealPressed() => StartRound();
    public void StartRound() => round.Deal();
    public void OnHitPressed() => round.Hit();
    public void OnDoublePressed() => round.Double();
    public void OnStandPressed() => round.Stand();
    public void SpawnExtraCardForPlayer() => round.DrawExtraCard();

    public void ResolveCombat(bool playerBusted)
    {
        if (round.TryResolve(playerBusted, out var result, out var log))
            StartCoroutine(PlayResolution(result, log, playerBusted));
    }

    private System.Collections.IEnumerator PlayResolution(CombatResolver.Result result, CombatEffectRecorder log, bool busted)
    {
        yield return round.RevealRemaining();
        yield return Animation.Play(result, log, busted, () => round.ApplyImpact(result, busted));
        round.Reflect(result);
        yield return round.Collect();
        yield return levels.EndTurnSequence();
    }

    public void OnRerollBuffsPressed() => buffs.Reroll();
    public void ProceedToNextLevel() => levels.Advance();

    private int lastForgeLevel;
    internal void AfterBuffs()
    {
        if (LevelManager.IsEliteLevel(currentLevel) && playerDeck && playerDeck.Forge && levelText && levelText.canvas)
        {
            if(lastForgeLevel==currentLevel) return;
            lastForgeLevel=currentLevel;
            ui.SetPanels(false,false);
            ForgeUI.Open(this);
            return;
        }
        ShowShop();
    }

    internal void ShowShop()
    {
        ui.SetPanels(false, false);
        if (shopManager) shopManager.OpenShop();
    }

    public void TryBuyItemFromShop(ItemData item, ItemSlot slot)
    {
        if (shopManager) shopManager.TryBuyItem(item, slot);
    }

    public void TryUseItem(ItemData item)
    {
        if (!round.IsPlayerTurn || DeckTracker.Visible || !player.inventory.Contains(item)) return;
        if (hasPlayerHit)
        {
            ShowNotification("ĐÃ RÚT BÀI! KHÔNG THỂ DÙNG!");
            return;
        }
        if (!hitButton.interactable && !standButton.interactable)
        {
            ShowNotification("KHÔNG PHẢI LƯỢT CỦA BẠN!");
            return;
        }
        if (!item.OnUse(this))
        {
            SfxManager.Play(Sfx.Deny);
            ShowNotification("KHÔNG CẦN DÙNG LÚC NÀY!");
            return;
        }

        ConsumeItem(item);
    }

    internal void ConsumeItem(ItemData item)
    {
        player.RemoveItem(item);
        SfxManager.Play(Sfx.Item);
        if (inventoryUI) inventoryUI.RefreshInventoryUI();
    }

    public void AddTempScoreBonus(int amount)
    {
        tempScoreBonus += amount;
        ui.ShowPlayerScore();
        string potion = amount > 0 ? "TĂNG TRƯỞNG" : "LINH HOẠT";
        ShowNotification($"UỐNG THUỐC {potion} ({amount:+0;-0;0})");
    }

    public void MultiplyTempDamage(float multiplier, ItemData item = null, RuntimeBuff buff = null)
    {
        tempDamageMultiplier *= multiplier;
        Modifiers.Add(tempDamageMultiplier,item,buff);
        if (item) ShowNotification($"{item.itemName}  x{tempDamageMultiplier}");
    }

    public void AddTempBlock(int amount, ItemData source = null)
    {
        Modifiers.Shield = source;
        tempBlock += amount;
        ShowNotification($"ĐÃ BẬT KHIÊN ({amount} GIÁP)");
    }

    public CardData PeekNextCard() => playerDeck.drawPile.Count > 0 ? playerDeck.drawPile[0] : null;
    public void ShowSpyglassUI(CardData card) => ShowNotification($"SOI THẤY LÁ: {card.value}");
    public void UseTimeClockItem() => round.RedrawPlayerHand();
    public void UpdateResultText(string msg) => ui.SetResult(msg);
    public void ShowNotification(string msg) => ui.Notify(msg);
    public void OnRetryPressed() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    public void OnMenuPressed() => SceneManager.LoadScene("MainMenu");
}
