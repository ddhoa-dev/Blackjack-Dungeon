using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// GameManager giữ các reference đã gán trong Scene. Lớp này quản lý hiển thị bàn chơi.
internal sealed class BattleUI
{
    private readonly GameManager gm;
    private GameObject hiddenCard;

    internal BattleUI(GameManager gm)
    {
        this.gm = gm;
    }

    internal void ShowHero(HeroData hero)
    {
        if (!gm.heroPortraitUI || hero == null) return;
        gm.heroPortraitUI.sprite = hero.portrait;
        gm.heroPortraitUI.preserveAspect = true;
    }

    internal void ShowEnemy(EnemyData enemy)
    {
        gm.enemy.SetupVisuals(enemy.enemyName, enemy.portrait);
        var ability = enemy.abilityLogic;
        if (gm.enemyTooltipTrigger != null)
        {
            gm.enemyTooltipTrigger.header = "";
            gm.enemyTooltipTrigger.content = ability != null ? ability.description : "Quái thường.";
        }

        if (gm.enemyAbilityText)
            gm.enemyAbilityText.text = ability != null ? $"<color=red>⚠️ {ability.description}</color>" : "";
    }

    internal void SetPanels(bool betting, bool gameplay)
    {
        if (gm.bettingPanel) gm.bettingPanel.SetActive(betting);
        if (gm.gameplayPanel) gm.gameplayPanel.SetActive(gameplay);
    }

    internal void ShowBetting()
    {
        if (gm.notificationText)
        {
            gm.notificationText.DOKill();
            gm.notificationText.alpha = 0;
        }
        ClearCards(gm.playerHandArea);
        ClearCards(gm.dealerHandArea);
        hiddenCard = null;
        SetResult("");
        if (gm.scoreText) gm.scoreText.text = "";
        if (gm.enemyScoreText) gm.enemyScoreText.text = "";
        SetPanels(true, false);
        gm.clearButton.interactable = true;
        RefreshBet();

        if (gm.levelText)
        {
            int turn = gm.currentBattleTurn + 1;
            string color = turn >= gm.turnLimitBeforeBurn ? "red" : "white";
            gm.levelText.text = $"LEVEL {gm.currentLevel} <size=60%><color={color}>(Turn {turn}/{gm.turnLimitBeforeBurn})</color></size>";
        }
    }

    internal void RefreshBet(bool animate = false)
    {
        ShowDamage();
        if (animate && gm.betAmountText)
            gm.betAmountText.transform.DOPunchScale(Vector3.one * 0.2f, 0.1f);

        gm.dealButton.interactable = gm.currentBet > 0;
        if (gm.betButtons == null || gm.betValues == null) return;

        int available = gm.player.CurrentHP - gm.currentBet;
        for (int i = 0; i < gm.betButtons.Length && i < gm.betValues.Length; i++)
        {
            if (gm.betButtons[i]) gm.betButtons[i].interactable = gm.betValues[i] <= available;
        }
    }

    internal void ShowDamage()
    {
        if (gm.betAmountText) gm.betAmountText.text = "DMG: " + gm.currentBet;
    }

    internal void ShowPlayerTurn()
    {
        SetPanels(false, true);
        gm.hitButton.interactable = true;
        gm.standButton.interactable = true;
        gm.doubleButton.interactable = gm.player.CurrentHP >= gm.currentBet * 2;
        SetResult("VS");
    }

    internal void LockActions()
    {
        gm.hitButton.interactable = gm.standButton.interactable = gm.doubleButton.interactable = false;
    }

    internal void ShowPlayerScore()
    {
        if (!gm.scoreText) return;
        int bonus = gm.tempScoreBonus;
        string suffix = "";
        if (bonus > 0) suffix = $" <color=green>(+{bonus})</color>";
        else if (bonus < 0) suffix = $" <color=red>({bonus})</color>";
        gm.scoreText.text = "Bạn: " + gm.CalculateScore(gm.playerHand) + suffix;
    }

    internal void ShowDealerScore(bool revealed)
    {
        if (!gm.enemyScoreText) return;
        if (revealed) gm.enemyScoreText.text = "Địch: " + gm.CalculateScore(gm.dealerHand);
        else if (gm.dealerHand.Count > 0) gm.enemyScoreText.text = "Địch: " + gm.dealerHand[0].value + " + ?";
        else gm.enemyScoreText.text = "";
    }

    internal static void ClearCards(Transform area)
    {
        foreach (Transform child in area) Object.Destroy(child.gameObject);
    }

    internal void ShowCard(CardData card, Transform area, bool hidden)
    {
        GameObject view = Object.Instantiate(gm.cardPrefab, area);
        if (hidden) hiddenCard = view;
        SetCardFace(view, card, hidden);
        view.transform.localScale = Vector3.zero;
        view.transform.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack);
    }

    private void SetCardFace(GameObject view, CardData card, bool hidden)
    {
        view.GetComponent<Image>().sprite = hidden ? gm.cardBackSprite : card.cardImage;
        view.GetComponentInChildren<TextMeshProUGUI>().text = hidden ? "" : card.value.ToString();
    }

    internal void RevealHoleCard()
    {
        if (!hiddenCard || gm.dealerHand.Count < 2) return;
        var view = hiddenCard;
        CardData card = gm.dealerHand[1];
        view.transform.DOScale(new Vector3(0, 1, 1), 0.2f).OnComplete(() =>
        {
            if (!view || view != hiddenCard) return;
            SetCardFace(view, card, false);
            SfxManager.Play(Sfx.Flip);
            view.transform.DOScale(Vector3.one, 0.2f);
            ShowDealerScore(true);
        });
    }

    internal void SetResult(string message)
    {
        if (gm.resultText) gm.resultText.text = message;
    }

    internal void ShowCombatResult(CombatResolver.Result result, bool playerBusted)
    {
        if (gm.betAmountText && result.Outcome != CombatResolver.Outcome.Push)
            gm.betAmountText.text = "DMG: " + result.Damage;
        switch (result.Outcome)
        {
            case CombatResolver.Outcome.Win:
                SfxManager.Play(result.Blackjack ? Sfx.Blackjack : Sfx.Strike);
                string prefix = result.Blackjack ? "<color=yellow>BLACKJACK!</color> " : "";
                Notify($"{prefix}THẮNG! GÂY {result.Damage} ST");
                break;
            case CombatResolver.Outcome.Loss:
                SfxManager.Play(playerBusted ? Sfx.Bust : result.Damage == 0 ? Sfx.Block : Sfx.Hurt);
                Notify(result.Damage == 0 ? "ĐỠ TOÀN BỘ!" : $"THUA! NHẬN {result.Damage} SÁT THƯƠNG");
                break;
            case CombatResolver.Outcome.Push:
                SfxManager.Play(Sfx.Push);
                Notify("HÒA! THU HỒI CƯỢC");
                break;
        }
    }

    internal void Notify(string message)
    {
        var text = gm.notificationText;
        if (!text) return;
        text.DOKill();
        text.transform.DOKill(true);
        text.text = message;
        text.alpha = 1f;
        text.transform.localScale = Vector3.one;
        text.transform.DOPunchScale(Vector3.one * 0.2f, 0.2f);
        text.DOFade(0f, 0.5f).SetDelay(1f);
    }

    internal void ShowBurn()
    {
        SfxManager.Play(Sfx.Burn);
        Notify($"<color=red>THIÊU ĐỐT! (-{gm.burnDamageAmount} HP)</color>");
        if (CombatSettings.Shake && gm.notificationText) gm.notificationText.transform.DOShakePosition(0.5f, 10f);
    }

    internal void ShowGameOver()
    {
        SfxManager.Play(Sfx.GameOver);
        SetPanels(false, false);
        if (gm.gameOverPanel) gm.gameOverPanel.SetActive(true);
        if (gm.endTitleText) gm.endTitleText.text = "BẠN THUA RỒI!";
    }
}
