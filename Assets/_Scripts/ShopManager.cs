using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ShopManager : MonoBehaviour
{
    private const string GlassId = "spyglass";

    [Header("References")]
    public GameManager gameManager;
    public GameObject shopPanel;
    public Transform itemsContainer; // Nơi chứa các nút item
    public GameObject itemSlotPrefab; // Prefab ItemSlot chúng ta đã làm
    public TextMeshProUGUI playerGoldText;

    [Header("Data")]
    public List<ItemData> allPossibleItems; // Kéo tất cả item vào đây (trừ bình máu)
    public ItemData healthPotion; // Kéo riêng bình máu vào đây để đảm bảo luôn xuất hiện

    void Start()
    {
        // Ẩn shop lúc đầu
        if (shopPanel) shopPanel.SetActive(false);
    }

    public void OpenShop()
    {
        shopPanel.SetActive(true);
        UpdateGoldUI();
        GenerateShopItems();
    }

    public void CloseShop()
    {
        shopPanel.SetActive(false);
        // Gọi sang GameManager để sang màn chơi tiếp theo
        gameManager.ProceedToNextLevel();
    }

    private static bool IsGlass(ItemData item) => item != null && item.id == GlassId;

    void GenerateShopItems()
    {
        // 1. Xóa đồ cũ trong shop (nếu có)
        foreach (Transform child in itemsContainer) Destroy(child.gameObject);

        // 2. Tạo danh sách hàng hóa đợt này
        List<ItemData> shopStock = new List<ItemData>();

        // Slot 1: Luôn là Bình Máu
        shopStock.Add(healthPotion);

        // Slot 2-6: Random item (cho phép trùng lặp)
        for (int i = 0; i < 5; i++)
        {
            if (allPossibleItems.Count > 0)
            {
                ItemData randomItem = allPossibleItems[Random.Range(0, allPossibleItems.Count)];
                shopStock.Add(randomItem);
            }
        }

        var hero = gameManager.GetCurrentHero();
        bool isPain = hero != null && hero.passiveType == HeroPassiveType.DiscountSpyglass;
        if (isPain && !shopStock.Exists(IsGlass))
        {
            // Chỉ thay một ô ngẫu nhiên khi thiếu Glass. Ô 0 dành cho Health Potion.
            var glass = allPossibleItems.Find(IsGlass);
            if (glass != null)
                shopStock[Random.Range(1, shopStock.Count)] = glass;
            else
                Debug.LogWarning("ShopManager: Thiếu Glass (spyglass) trong allPossibleItems.");
        }

        int discount = 0;
        foreach (var buff in gameManager.player.activeBuffs)
            if (buff.data is Buff_StatModifier stats)
                discount = Mathf.Max(discount, stats.ShopDiscount(buff.level));

        // 3. Sinh ra UI cho từng món
        foreach (ItemData item in shopStock)
        {
            GameObject slotObj = Instantiate(itemSlotPrefab, itemsContainer);
            ItemSlot slotScript = slotObj.GetComponent<ItemSlot>();

            ItemData itemDisplay = item;
            int price = isPain && IsGlass(item) ? Mathf.Max(0, item.price - 10) : item.price;
            // Trừ phần giảm làm tròn xuống để giá cuối cùng làm tròn lên.
            price -= price * discount / 100;
            if (price != item.price)
            {
                itemDisplay = Instantiate(item);
                itemDisplay.price = price;
            }

            slotScript.Setup(itemDisplay, gameManager, true);
        }
    }

    // Hàm mua đồ (Được gọi từ ItemSlot khi click)
    public void TryBuyItem(ItemData item, ItemSlot slotUI)
    {
        if (gameManager.player.currentGold >= item.price)
        {
            if (!gameManager.player.IsInventoryFull())
            {
                // Trừ tiền
                gameManager.player.AddGold(-item.price);

                // Thêm vào túi
                gameManager.player.AddItem(item);
                SfxManager.Play(Sfx.Buy);

                // Cập nhật UI
                UpdateGoldUI();

                slotUI.Setup(null, gameManager, true); // Keep the other offers in their original positions.

                Debug.Log("Mua thành công!");
            }
            else
            {
                var player = gameManager.player;
                SfxManager.Play(Sfx.Deny);
                gameManager.ShowNotification($"<color=#FF957E>TÚI ĐỒ ĐÃ ĐẦY ({player.inventory.Count}/{player.maxInventorySlots})!</color>");
            }
        }
        else
        {
            SfxManager.Play(Sfx.Deny);
            gameManager.ShowNotification("<color=#FF957E>KHÔNG ĐỦ TIỀN!</color>");
        }
    }

    void UpdateGoldUI()
    {
        if (playerGoldText) playerGoldText.text = gameManager.player.GoldLabel;
    }
}
