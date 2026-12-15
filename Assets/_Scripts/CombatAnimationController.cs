using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

internal sealed class CombatAnimationController
{
    private readonly GameManager gm;
    private BuffActivationUI ui;

    internal CombatAnimationController(GameManager gm) => this.gm = gm;

    internal void Init()
    {
        if (!gm.levelText || !gm.levelText.canvas) return;
        ui = new BuffActivationUI(gm,gm.levelText.canvas.rootCanvas);
        gm.player.BuffChanged += OnUpgrade;
    }

    private void OnUpgrade(RuntimeBuff buff)
    {
        if (!(buff.data is Buff_StatModifier stat)) return;
        if (stat.statType == Buff_StatModifier.StatType.MaxHP_Percent)
        {
            if (gm.player.hpText) ui.Pulse(gm.player.hpText.transform, buff.data.icon);
        }
        else if (gm.inventoryUI && gm.inventoryUI.backpackButton)
            ui.Pulse(gm.inventoryUI.backpackButton.transform, buff.data.icon);
    }

    internal void Thorns(RuntimeBuff buff, int damage)
    {
        if (ui == null) return;
        ui.Reward(buff.data.icon, buff.data.buffName, $"-{damage} HP", false, 670);
        if (gm.enemy.portraitImage) ui.Pulse(gm.enemy.portraitImage.transform, buff.data.icon);
    }

    internal void CardReward(Sprite icon,string title,string value,bool hp) => ui?.Reward(icon,title,value,hp);

    internal void Reward(RuntimeBuff buff, int hp, int gold)
    {
        if (ui != null && (hp > 0 || gold > 0))
            ui.Reward(buff, hp > 0 ? $"+{hp} HP" : $"+{gold} vàng", hp > 0);
    }

    // One clock drives the counter, card highlights, particles and impact, including fast-forward.
    internal IEnumerator Play(CombatResolver.Result result, CombatEffectRecorder log, bool busted, Action impact)
    {
        if (ui == null || result.Outcome == CombatResolver.Outcome.Push)
        {
            impact();
            yield break;
        }
        var events = EventSystem.current;
        bool navigation = events && events.sendNavigationEvents;
        if (events)
        {
            events.SetSelectedGameObject(null);
            events.sendNavigationEvents = false;
        }
        if (gm.inventoryUI) gm.inventoryUI.CloseInventory();
        if (TooltipSystem.current) TooltipSystem.current.Hide();

        bool attack = result.Outcome == CombatResolver.Outcome.Win;
        var target = attack ? gm.enemy : gm.player;
        int hp = target.CurrentHP;
        int enemyHP = gm.enemy.CurrentHP;
        int count = log.Steps.Count;
        float beat = Mathf.Min(.435f,2.08f / Mathf.Max(1,count));
        float lead = count == 0 ? .09f : .15f;
        float launch = lead + count * beat;
        float contact = launch + .21f;
        float time = 0f;
        int last = -1;
        bool landed = false;
        try
        {
            ui.Begin(attack,busted,count);
            while (time < contact + .52f)
            {
                if (Time.timeScale > 0f)
                {
                    if (Input.GetKeyDown(KeyCode.Space)) break;
                    if (time >= contact)
                    {
                        if (!landed)
                        {
                            landed = true;
                            impact();
                            ui.Hit(result.Damage, hp, gm.enemy.CurrentHP - enemyHP);
                        }
                        ui.AfterHit(Mathf.Clamp01((time-contact)/.52f));
                    }
                    else if (time >= launch)
                    {
                        ui.Launch((time-launch)/.21f,result.Damage);
                    }
                    else if (time >= lead)
                    {
                        int i = Mathf.Min(count-1,(int)((time-lead)/beat));
                        var step = log.Steps[i];
                        if (i != last)
                        {
                            last = i;
                            ui.ShowStep(step,i,count);
                        }
                        ui.AnimateStep(step,Mathf.Clamp01((time-lead)/beat-i));
                    }
                    time += Time.deltaTime * CombatSettings.Speed;
                }
                yield return null;
            }
        }
        finally
        {
            if (events) events.sendNavigationEvents = navigation;
            ui.Reset();
        }
        if (!landed) impact();
    }
}
