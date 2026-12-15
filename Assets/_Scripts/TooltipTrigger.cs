using UnityEngine;
using UnityEngine.EventSystems; // Bắt buộc để dùng IPointerEnter

public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string header;
    [TextArea] public string content;

    // Hàm gọi khi chuột bay vào
    public void OnPointerEnter(PointerEventData eventData)
    {
        // Gọi hệ thống để hiện bảng
        if (TooltipSystem.current && (!string.IsNullOrWhiteSpace(content) || !string.IsNullOrWhiteSpace(header)))
            TooltipSystem.current.Show(content, header, this);
    }

    // Hàm gọi khi chuột bay ra
    public void OnPointerExit(PointerEventData eventData)
    {
        if (TooltipSystem.current) TooltipSystem.current.HideFor(this);
    }

    void OnDisable()
    {
        if (TooltipSystem.current) TooltipSystem.current.HideFor(this);
    }
}
