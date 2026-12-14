using System.Collections;
using UnityEngine;

// Quản lý vòng đời của một màn, bao gồm các hiệu ứng cuối lượt và phần thưởng.
internal sealed class LevelManager
{
    private readonly GameManager gm;
    private readonly BattleUI ui;
    private readonly RoundController round;
    private readonly BuffSelectionManager buffs;
    private EnemyData enemy;
    private RuntimeBuff healingBuff;
    private int healed;

    internal LevelManager(GameManager gm, BattleUI ui, RoundController round, BuffSelectionManager buffs)
    {
        this.gm = gm;
        this.ui = ui;
        this.round = round;
        this.buffs = buffs;
    }

    internal static bool IsEliteLevel(int level) => level % 3 == 0;

    internal void Advance()
    {
        gm.currentLevel++;
        StartLevel();
    }

    internal void StartLevel()
    {
        gm.currentBattleTurn = 0;
        gm.hasSlimeRevived = false;
        gm.poisonStacks = 0;

        // Giữ thứ tự sử dụng Random của bản cũ, kể cả khi hai bên dùng chung DeckManager.
        if (gm.playerDeck) gm.playerDeck.InitializeDeck();
        if (gm.enemyDeck) gm.enemyDeck.InitializeDeck();
        enemy = IsEliteLevel(gm.currentLevel)
            ? gm.eliteEnemiesList[Random.Range(0, gm.eliteEnemiesList.Count)]
            : gm.normalEnemyData;
        round.PrepareLevel(enemy.abilityLogic);

        float multiplier = Mathf.Pow(1.1f, gm.currentLevel - 1);
        gm.enemy.Initialize(Mathf.RoundToInt(enemy.baseHP * multiplier));
        ui.ShowEnemy(enemy);
        healingBuff = null;
        healed = 0;
        foreach (var buff in gm.player.activeBuffs)
        {
            int hp = gm.player.CurrentHP;
            buff.data.OnLevelStart(gm, buff.level);
            if (gm.player.CurrentHP > hp)
            {
                healingBuff = buff;
                healed = gm.player.CurrentHP-hp;
            }
        }

        var hero = gm.GetCurrentHero();
        if (gm.eliteEnemiesList.Contains(enemy) && gm.battleIntroUI && hero != null)
        {
            ui.SetPanels(false, false);
            gm.battleIntroUI.PlayIntroSequence(hero, enemy, OnIntroFinished);
        }
        else
        {
            OnIntroFinished();
        }
    }

    private void OnIntroFinished()
    {
        round.ShowBettingPhase();
        if (healingBuff != null) gm.Animation.Reward(healingBuff, healed, 0);
        if (gm.notificationText) gm.notificationText.alpha = 0f;
    }

    internal IEnumerator EndTurnSequence()
    {
        if (gm.enemy.CurrentHP > 0 && gm.player.CurrentHP > 0)
        {
            gm.currentBattleTurn++;
            bool shouldBurn = gm.currentBattleTurn >= gm.turnLimitBeforeBurn;
            bool hasPoison = gm.poisonStacks > 0;
            if (hasPoison || shouldBurn) yield return new WaitForSeconds(1.5f);

            // Độc có hiệu lực ngay từ lượt đầu. Nếu chết vì độc thì bỏ qua Burn.
            if (enemy.abilityLogic != null) enemy.abilityLogic.OnTurnEnd(gm);
            if (shouldBurn && gm.player.CurrentHP > 0 && gm.enemy.CurrentHP > 0)
            {
                if (hasPoison) yield return new WaitForSeconds(1f);
                ui.ShowBurn();
                yield return new WaitForSeconds(0.5f);
                gm.player.TakeDamage(gm.burnDamageAmount);
            }
        }

        if (gm.player.CurrentHP <= 0)
        {
            ui.ShowGameOver();
        }
        else if (gm.enemy.CurrentHP > 0 || (enemy.abilityLogic != null && enemy.abilityLogic.OnTryRevive(gm)))
        {
            gm.After(.95f / CombatSettings.Speed, round.ShowBettingPhase);
        }
        else
        {
            CompleteLevel();
        }
    }

    private void CompleteLevel()
    {
        int reward = IsEliteLevel(gm.currentLevel) ? 70 : 30;
        gm.player.AddGold(reward);
        SfxManager.Play(Sfx.Victory);
        foreach (var buff in gm.player.activeBuffs)
        {
            int gold = gm.player.currentGold;
            buff.data.OnEnemyKilled(gm, enemy, buff.level);
            gm.Animation.Reward(buff, 0, gm.player.currentGold-gold);
        }
        ui.Notify($"ĐỊCH ĐÃ BẠI! (+{reward} Vàng)");

        var hero = gm.GetCurrentHero();
        if (hero != null && hero.passiveType == HeroPassiveType.HealOnLevel)
            gm.player.Heal(50);

        if (gm.levelsPerBuff > 0 && gm.currentLevel % gm.levelsPerBuff == 0)
            gm.After(1f, buffs.ShowBuffSelection);
        else
            gm.After(1f, gm.ShowShop);
    }
}
