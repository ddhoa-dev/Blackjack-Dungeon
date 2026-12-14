using UnityEngine;
using UnityEngine.UI;
using static BuffView;

public sealed class BuffHUD : MonoBehaviour
{
    private static BuffHUD current;
    internal static bool Visible => current && current.overview != null && current.overview.Visible;
    private GameManager gm;
    private RoundController round;
    private BuffOverviewUI overview;
    private RectTransform root, hint;
    private Button portrait;
    private BuffIconUI feedback;
    private RuntimeBuff latest;

    internal static void Attach(GameManager game, Canvas canvas, RoundController controller)
    {
        var r = Rect(canvas.transform,"Hero dossier",0,0,0,0);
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
        var view = new BuffView(gm.levelText.font, gm.buffTheme);
        overview = new BuffOverviewUI(root,view,gm.player.activeBuffs,Close,gm.GetCurrentHero());
        overview.Fit(root.rect.size);
        if (gm.heroPortraitUI)
        {
            var target = gm.heroPortraitUI.rectTransform;
            BuffView.Button(target,Open);
            portrait = target.GetComponent<Button>();
            hint = Box(target,"Profile hint",0,108,266,54,"#120E17EF");
            view.Label(hint,"Hồ sơ & Buff  [B]",0,0,254,48,27,Gold);
            hint.gameObject.SetActive(false);
            feedback = target.gameObject.AddComponent<BuffIconUI>();
            feedback.ShowTip = () => hint.gameObject.SetActive(portrait.interactable && !overview.Visible);
            feedback.HideTip = HideHint;
        }
        gm.player.BuffChanged += Refresh;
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
        if (root && overview != null) overview.Fit(root.rect.size);
    }

    private bool CanOpen()
    {
        if (DeckTracker.Visible || Time.timeScale <= 0) return false;
        return round.CanInspectBuffs || (gm.buffSelectionPanel && gm.buffSelectionPanel.activeInHierarchy)
            || (gm.shopManager && gm.shopManager.shopPanel && gm.shopManager.shopPanel.activeInHierarchy)
            || (gm.gameOverPanel && gm.gameOverPanel.activeInHierarchy);
    }

    private void Update()
    {
        bool available = CanOpen();
        if (portrait)
        {
            portrait.interactable = available && !overview.Visible;
            if (!portrait.interactable) HideHint();
        }
        if (!available && overview.Visible) Close();
        if (!Input.GetKeyDown(KeyCode.B)) return;
        if (overview.Visible) Close();
        else Open();
    }

    private void HideHint()
    {
        if (hint && hint.gameObject.activeSelf) hint.gameObject.SetActive(false);
    }

    private void Open()
    {
        if (!CanOpen() || overview.Visible) return;
        HideHint();
        if (TooltipSystem.current) TooltipSystem.current.Hide();
        root.SetAsLastSibling();
        overview.Open(latest);
        latest = null;
    }

    internal static bool CloseIfOpen()
    {
        if (!current || !current.overview.Visible) return false;
        current.Close();
        return true;
    }

    private void Close() => overview.Hide();

    private void Refresh(RuntimeBuff changed)
    {
        if (overview.Visible) overview.Open(changed);
        else
        {
            latest = changed;
            if (feedback) feedback.Pulse(changed.level > 1);
        }
    }
}
