using UnityEngine;
using UnityEngine.UI;

public class ItemSlot : MonoBehaviour
{
    [Header("UI Components")]
    public Image iconImage;
    public Button button;

    // Tham chiếu đến Tooltip có sẵn của bạn
    public TooltipTrigger tooltipTrigger;

    private ItemData itemData;
    private bool isShopSlot; // True = Hàng trong shop (Mua), False = Hàng trong túi (Dùng)
    private GameManager gm;
    private TMPro.TextMeshProUGUI priceLabel;

    public void Setup(ItemData item, GameManager gameManager, bool isShop)
    {
        itemData = item;
        gm = gameManager;
        isShopSlot = isShop;

        // Cập nhật hình ảnh
        if (item != null)
        {
            iconImage.sprite = item.icon;
            iconImage.enabled = true;
            button.interactable = true;

            iconImage.preserveAspect = true;
            if (isShop && gm && gm.levelText)
            {
                if (!priceLabel)
                {
                    var view = new BuffView(gm.levelText.font, gm.buffTheme);
                    var plate = BuffView.Frame(transform, "Price", 0, 91, 130, 44);
                    priceLabel = view.Label(plate, "", 0, 0, 116, 40, 29);
                }
                priceLabel.color = BuffView.Tint(BuffView.Cream);
                priceLabel.text = $"{item.price}g";
            }
            if (priceLabel) priceLabel.transform.parent.gameObject.SetActive(isShop);

            if (tooltipTrigger)
            {
                tooltipTrigger.header = item.itemName;
                tooltipTrigger.content = item.description;
            }
        }
        else
        {
            // Ô trống
            iconImage.enabled = false;
            button.interactable = false;
            if (priceLabel)
            {
                priceLabel.transform.parent.gameObject.SetActive(isShop);
                priceLabel.text = "Đã bán";
                priceLabel.color = BuffView.Tint("#BEAFA2");
            }
            if (tooltipTrigger) tooltipTrigger.header = tooltipTrigger.content = "";
        }
    }

    // Hàm gọi khi người chơi bấm vào nút
    public void OnClick()
    {
        if (TooltipSystem.current) TooltipSystem.current.Hide();

        if (itemData == null) return;

        if (isShopSlot)
        {
            // [QUAN TRỌNG] Gọi hàm này để thực hiện trừ tiền và lấy đồ
            if (gm != null)
            {
                gm.TryBuyItemFromShop(itemData, this);
            }
            else
            {
                Debug.LogError("Chưa kết nối GameManager cho ItemSlot!");
            }
        }
        else
        {
            // Logic Dùng item trong balo
            if (gm != null) gm.TryUseItem(itemData);
        }
    }

}
