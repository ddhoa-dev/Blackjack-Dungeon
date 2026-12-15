using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BuffView;

public class TooltipSystem : MonoBehaviour
{
    public static TooltipSystem current;
    public GameObject tooltipPanel;
    public TextMeshProUGUI contentText;
    public RectTransform rectTransform;
    private TooltipTrigger owner;
    private RectTransform canvasRect;
    private Camera uiCamera;
    private const float Padding = 25, Edge = 18;

    void Awake()
    {
        current = this;
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        canvasRect = (RectTransform)canvas.transform;
        uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        // Measure the wrapped description once on hover, independently of the scene's fixed layout.
        if (TryGetComponent<LayoutGroup>(out var layout)) layout.enabled = false;
        if (TryGetComponent<ContentSizeFitter>(out var fitter)) fitter.enabled = false;
        GetComponent<Image>().color = Tint("#896949");
        var lining = Box(rectTransform, "Lining", 0, 0, -6, -6, "#1C1920");
        lining.anchorMin = Vector2.zero;
        lining.anchorMax = Vector2.one;
        lining.SetAsFirstSibling();
        var shade = GetComponent<Shadow>() ?? gameObject.AddComponent<Shadow>();
        shade.effectColor = Tint("#08060AC0");
        shade.effectDistance = new Vector2(4, -6);
        contentText.raycastTarget = false;
        contentText.color = Tint("#E3DCD1");
        contentText.alignment = TextAlignmentOptions.TopLeft;
        contentText.textWrappingMode = TextWrappingModes.Normal;
        contentText.enableAutoSizing = false;
        contentText.fontSize = 29;
        contentText.lineSpacing = 5;
        var text = contentText.rectTransform;
        text.anchorMin = text.anchorMax = text.pivot = new Vector2(.5f, .5f);
        text.anchoredPosition = Vector2.zero;
        Hide();
    }

    void LateUpdate() => FollowPointer();

    private void FollowPointer()
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Input.mousePosition, uiCamera, out var mouse)) return;
        var bounds = canvasRect.rect;
        Vector2 half = rectTransform.rect.size * .5f;
        float x = mouse.x + Edge + half.x;
        float y = mouse.y - Edge - half.y;
        if (x + half.x > bounds.xMax - Edge) x = mouse.x - Edge - half.x;
        if (y - half.y < bounds.yMin + Edge) y = mouse.y + Edge + half.y;
        rectTransform.localPosition = new Vector3(
            Mathf.Clamp(x, bounds.xMin + Edge + half.x, bounds.xMax - Edge - half.x),
            Mathf.Clamp(y, bounds.yMin + Edge + half.y, bounds.yMax - Edge - half.y), 0);
    }

    public void Show(string content, string header = "", TooltipTrigger source = null)
    {
        owner = source;
        tooltipPanel.SetActive(true);
        rectTransform.SetAsLastSibling();
        contentText.text = string.IsNullOrEmpty(header) ? content
            : $"<color=#E3C29D><b><size=115%>{header}</size></b></color>\n<line-height=35%>\n</line-height>{content}";
        float width = Mathf.Min(440, canvasRect.rect.width - 2 * (Padding + Edge));
        float height = Mathf.Ceil(contentText.GetPreferredValues(contentText.text, width, Mathf.Infinity).y);
        contentText.rectTransform.sizeDelta = new Vector2(width, height);
        rectTransform.sizeDelta = new Vector2(width + 2 * Padding, height + 2 * Padding);
        FollowPointer();
    }

    internal void HideFor(TooltipTrigger source)
    {
        if (source == owner) Hide();
    }

    public void Hide()
    {
        owner = null;
        tooltipPanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }
}
