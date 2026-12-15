using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using DG.Tweening;

[System.Serializable]
public class RuntimeBuff
{
    public BuffData data;
    public int level;
    [HideInInspector] public GameObject iconObj; // [FIX] Thêm biến này để quản lý icon UI

    public RuntimeBuff(BuffData d, int l)
    {
        data = d;
        level = l;
    }
}

public class CharacterBase : MonoBehaviour
{
    [Header("Cấu hình")]
    public int baseMaxHP = 1000; // [FIX] Thêm biến gốc
    public int maxHP;            // Biến thực tế (sau khi cộng buff)

    [Header("UI Hiển thị")]
    public Image portraitImage;
    public Image hpBarFill;      // [FIX] Thêm biến thanh máu
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI hpText;
    public TextMeshProUGUI goldText;

    [Header("Buff UI")]
    public Transform buffContainer;     // [FIX] Nơi chứa icon buff
    public GameObject buffIconPrefab;   // [FIX] Prefab icon buff

    [Header("Inventory")]
    public List<ItemData> inventory = new List<ItemData>();
    public int maxInventorySlots = 6;
    public int currentHP;
    public int currentGold = 0;

    public List<RuntimeBuff> activeBuffs = new List<RuntimeBuff>();
    public event System.Action<RuntimeBuff> BuffChanged;

    public int CurrentHP => currentHP;

    public void Initialize(int overrideMaxHP = -1)
    {
        // Ưu tiên: override -> baseMaxHP inspector -> mặc định
        if (overrideMaxHP > 0) baseMaxHP = overrideMaxHP;
        else if (baseMaxHP <= 0) baseMaxHP = 1000; // Giá trị fallback

        // Tính toán chỉ số lần đầu
        RecalculateStats();

        StoredTenths = 0;
        PotionCharged = false;
        currentHP = maxHP; // Hồi đầy máu lúc đầu
        UpdateUI();
        UpdateGoldUI();
    }

    public void SetupVisuals(string name, Sprite sprite)
    {
        if (nameText) nameText.text = name;
        if (portraitImage && sprite) portraitImage.sprite = sprite;
    }

    public void AddGold(int amount)
    {
        currentGold += amount;
        UpdateGoldUI();
        Debug.Log($"Gold updated: {currentGold} (changed by {amount})");
        if (goldText) goldText.transform.DOPunchScale(Vector3.one * 0.2f, 0.2f);
    }

    // --- LOGIC BUFF ---
    public void AddOrUpgradeBuff(BuffData buffData)
    {
        RuntimeBuff existing = activeBuffs.Find(b => b.data.id == buffData.id);
        if (existing != null && existing.level >= BuffData.MaxLevel) return;

        if (existing != null)
        {
            if (existing.level < BuffData.MaxLevel)
            {
                existing.level++;
                Debug.Log($"Nâng cấp {buffData.buffName} lên cấp {existing.level}");

                // Cập nhật số level trên icon UI (nếu có)
                if (existing.iconObj)
                {
                    var txt = existing.iconObj.GetComponentInChildren<TextMeshProUGUI>();
                    if (txt) txt.text = existing.level.ToString();
                }
            }
        }
        else
        {
            RuntimeBuff newBuff = new RuntimeBuff(buffData, 1);

            // Tạo Icon UI cho buff mới
            if (buffIconPrefab && buffContainer)
            {
                GameObject icon = Instantiate(buffIconPrefab, buffContainer);
                icon.GetComponent<Image>().sprite = buffData.icon;
                icon.GetComponentInChildren<TextMeshProUGUI>().text = "1";
                // Add TooltipTrigger ở đây nếu muốn
                newBuff.iconObj = icon;
            }

            activeBuffs.Add(newBuff);
            existing = newBuff;
            Debug.Log($"Nhận mới {buffData.buffName} cấp 1");
        }

        // [QUAN TRỌNG] Tính lại chỉ số sau khi thay đổi buff
        RecalculateStats();
        if (buffData is Buff_Interest) UpdateGoldUI();
        BuffChanged?.Invoke(existing);
    }

    public int GetBuffLevel(BuffData buffData)
    {
        foreach (var b in activeBuffs)
        {
            if (b.data.id == buffData.id) return b.level;
        }
        return 0;
    }

    public bool HasBuff(BuffData buffData) // [THÊM] Hàm tiện ích
    {
        return GetBuffLevel(buffData) > 0;
    }

    // --- LOGIC TÍNH TOÁN SÁT THƯƠNG ---
    public int CalculateFinalOutgoingDamage(int baseDamage, int myScore, bool isDouble) =>
        CalculateFinalOutgoingDamage(baseDamage, myScore, isDouble, null);

    internal int CalculateFinalOutgoingDamage(int baseDamage, int myScore, bool isDouble, CombatEffectRecorder log)
    {
        int finalDmg = baseDamage;
        foreach (var b in activeBuffs)
        {
            int previous = finalDmg;
            finalDmg = b.data.OnCalculateOutgoingDamage(finalDmg, myScore, isDouble, b.level);
            log?.Record(previous, finalDmg, b);
        }
        return finalDmg;
    }

    public int CalculateFinalIncomingDamage(int incomingDamage, int enemyScore) =>
        CalculateFinalIncomingDamage(incomingDamage, enemyScore, null);

    internal int CalculateFinalIncomingDamage(int incomingDamage, int enemyScore, CombatEffectRecorder log)
    {
        int finalDmg = incomingDamage;
        foreach (var b in activeBuffs)
        {
            int previous = finalDmg;
            finalDmg = b.data.OnCalculateIncomingDamage(finalDmg, enemyScore, b.level);
            log?.Record(previous, finalDmg, b);
        }
        return finalDmg;
    }

    // --- CÁC HÀM CƠ BẢN ---
    public void TakeDamage(int damage)
    {
        currentHP -= damage;
        if (currentHP < 0) currentHP = 0;
        UpdateUI();
        if (hpText && damage > 0 && CombatSettings.Shake) hpText.transform.DOShakePosition(0.5f, 10f);
        if (hpBarFill) hpBarFill.transform.DOPunchScale(Vector3.one * 0.1f, 0.2f);
    }

    void UpdateUI()
    {
        if (hpText != null)
        {
            hpText.text = $"{currentHP}/{maxHP}";
            hpText.color = (currentHP < maxHP * 0.3f) ? new Color(1f, .76f, .67f) : Color.white;
        }
        // [FIX] Cập nhật thanh máu trượt
        if (hpBarFill != null)
        {
            hpBarFill.fillAmount = (float)currentHP / maxHP;
        }
    }

    internal RuntimeBuff InterestBuff => activeBuffs.Find(b => b.data is Buff_Interest);

    internal int InterestAt(int balance)
    {
        var buff = InterestBuff;
        return buff == null ? 0 : ((Buff_Interest)buff.data).Interest(balance, buff.level);
    }

    internal string GoldLabel => InterestBuff == null ? currentGold.ToString()
        : $"<size=68%>{currentGold}g  <color=#95EEA7>(+{InterestAt(currentGold)}g)</color></size>";

    void UpdateGoldUI()
    {
        if (goldText) goldText.text = GoldLabel;
    }

    internal RuntimeBuff OverhealBuff => activeBuffs.Find(b => b.data is Buff_Overheal);
    internal int StoredTenths { get; private set; }
    internal bool PotionCharged { get; set; }

    internal int Spendable(int bet) => Mathf.Min(StoredTenths, Mathf.Clamp(bet, 0, StoredTenths) * 10);
    internal void SpendOverheal(int tenths) => StoredTenths = Mathf.Max(0, StoredTenths - tenths);

    public void Heal(int amount) => Heal(amount, false);

    internal bool Heal(int amount, bool fromPotion)
    {
        if (amount <= 0) return false;
        int restored = Mathf.Clamp(maxHP - currentHP, 0, amount);
        var buff = OverhealBuff;
        if (buff != null && (!fromPotion || !PotionCharged))
        {
            int cap = Buff_Overheal.Capacity(buff.level) * 10;
            int gain = Mathf.Min(cap - StoredTenths, (amount - restored) * 10 + restored * buff.level);
            StoredTenths += gain;
            if (fromPotion && gain > 0) PotionCharged = true;
            if (restored == 0) return gain > 0;
        }
        if (restored == 0) return false;
        currentHP += restored;
        if (currentHP > maxHP) currentHP = maxHP;
        UpdateUI();
        if (hpText) hpText.transform.DOPunchScale(Vector3.one * 0.2f, 0.2f);
        return true;
    }

    public bool IsInventoryFull()
    {
        return inventory.Count >= maxInventorySlots;
    }

    public void AddItem(ItemData item)
    {
        if (!IsInventoryFull())
        {
            inventory.Add(item);
            Debug.Log($"Đã nhận: {item.itemName}");
        }
    }

    public void RemoveItem(ItemData item)
    {
        if (inventory.Contains(item))
        {
            inventory.Remove(item);
        }
    }

    //HÀM TÍNH LẠI STATS
    public void RecalculateStats()
    {
        // 1. Lưu lại MaxHP cũ trước khi tính toán
        int oldMaxHP = maxHP;

        // 2. Reset về gốc
        maxHP = baseMaxHP;
        maxInventorySlots = 6; // Reset số ô túi mặc định

        // 3. Duyệt qua tất cả buff để cộng chỉ số mới
        if (activeBuffs != null)
        {
            foreach (var buffInfo in activeBuffs)
            {
                buffInfo.data.ApplyStatModifiers(this, buffInfo.level);
            }
        }

        // 4. Chỉ hồi máu nếu MaxHP thực sự tăng lên
        int difference = maxHP - oldMaxHP;

        // Nếu có sự chênh lệch dương (VD: từ 1000 lên 1100 -> diff = 100)
        // Thì cộng thêm 100 vào máu hiện tại
        if (difference > 0)
        {
            currentHP += difference;
        }

        // 5. Đảm bảo máu không vượt quá giới hạn (đề phòng trường hợp giảm MaxHP)
        if (currentHP > maxHP) currentHP = maxHP;

        UpdateUI();
    }
}
