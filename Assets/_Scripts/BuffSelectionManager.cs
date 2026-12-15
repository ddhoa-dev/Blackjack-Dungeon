using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class BuffSelectionManager
{
    private const int RerollCost = 5;
    private const int ChoiceCount = 3;
    private readonly GameManager gm;
    private bool selecting;
    private bool hasRerolled;

    internal BuffSelectionManager(GameManager gm)
    {
        this.gm = gm;
    }

    internal void ShowBuffSelection()
    {
        selecting = true;
        hasRerolled = false;
        if (gm.buffSelectionPanel) gm.buffSelectionPanel.SetActive(true);
        if (gm.gameplayPanel) gm.gameplayPanel.SetActive(false);
        if (gm.buffRerollButton) gm.buffRerollButton.interactable = gm.player.currentGold >= RerollCost;
        GenerateChoices();
    }

    internal void Reroll()
    {
        if (!selecting || hasRerolled) return;
        if (gm.player.currentGold < RerollCost)
        {
            gm.ShowNotification($"KHÔNG ĐỦ {RerollCost}G!");
            if (gm.buffRerollButton)
                gm.buffRerollButton.transform.DOPunchPosition(Vector3.right * 10, 0.3f, 10);
            return;
        }

        gm.player.AddGold(-RerollCost);
        SfxManager.Play(Sfx.Reroll);
        hasRerolled = true;
        if (gm.buffRerollButton) gm.buffRerollButton.interactable = false;
        GenerateChoices();
        gm.ShowNotification($"ĐÃ ĐỔI LẠI! (-{RerollCost}G)");
    }

    private void GenerateChoices()
    {
        foreach (Transform child in gm.buffContainer)
        {
            child.gameObject.SetActive(false);
            Object.Destroy(child.gameObject);
        }

        var pool = new List<BuffData>();
        foreach (var buff in gm.allBuffsLibrary)
        {
            if (buff != null && gm.player.GetBuffLevel(buff) < BuffData.MaxLevel) pool.Add(buff);
        }

        if (pool.Count == 0)
        {
            Select(null);
            return;
        }

        int count = Mathf.Min(ChoiceCount, pool.Count);
        for (int i = 0; i < count; i++)
        {
            int index = Random.Range(0, pool.Count);
            CreateCard(pool[index]);
            pool.RemoveAt(index);
        }
    }

    private void CreateCard(BuffData buff)
    {
        var card = Object.Instantiate(gm.buffCardPrefab, gm.buffContainer);
        int level = gm.player.GetBuffLevel(buff) + 1;
        var texts = card.GetComponentsInChildren<TextMeshProUGUI>();
        if (texts.Length >= 1) texts[0].text = level > 1 ? $"{buff.buffName} {level}" : buff.buffName;
        if (texts.Length >= 2) texts[1].text = buff.GetDescription(level);
        var images = card.GetComponentsInChildren<Image>();
        if (images.Length >= 2) images[1].sprite = buff.icon;
        var button = card.GetComponentInChildren<Button>();
        if (button) button.onClick.AddListener(() => Select(buff));
    }

    private void Select(BuffData buff)
    {
        if (!selecting) return;
        selecting = false;
        if (buff != null)
        {
            gm.player.AddOrUpgradeBuff(buff);
            SfxManager.Play(Sfx.Buff);
        }
        if (gm.buffSelectionPanel) gm.buffSelectionPanel.SetActive(false);
        gm.AfterBuffs();
    }
}
