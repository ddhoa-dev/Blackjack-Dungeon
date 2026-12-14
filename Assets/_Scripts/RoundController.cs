using System.Collections.Generic;

// Quản lý đúng một ván từ đặt cược đến khi trả bài vào discard pile.
internal sealed class RoundController
{
    private enum Phase { Inactive, Betting, Player, Dealer, Resolving, Impact }

    private readonly GameManager gm;
    private readonly BattleUI ui;
    private Phase phase;
    private EnemyAbilityData ability;
    private bool doubled;

    internal RoundController(GameManager gm, BattleUI ui)
    {
        this.gm = gm;
        this.ui = ui;
    }

    internal bool IsPlayerTurn => phase == Phase.Player;
    internal bool CanInspectBuffs => phase == Phase.Betting || IsPlayerTurn;

    internal void PrepareLevel(EnemyAbilityData enemyAbility)
    {
        phase = Phase.Inactive;
        ability = enemyAbility;
    }

    internal void ShowBettingPhase()
    {
        phase = Phase.Betting;
        gm.isInstantWin = false;
        gm.playerHand.Clear();
        gm.dealerHand.Clear();
        gm.currentBet = 0;
        doubled = false;
        ui.ShowBetting();
        if (gm.player.CurrentHP <= gm.player.maxHP * 0.25f) SfxManager.Play(Sfx.Heartbeat);
    }

    internal void AddChip(int amount)
    {
        if (phase != Phase.Betting || amount <= 0 || amount > gm.player.CurrentHP - gm.currentBet) return;
        gm.currentBet += amount;
        SfxManager.Play(Sfx.Chip);
        ui.RefreshBet(animate: true);
    }

    internal void ClearBet()
    {
        if (phase != Phase.Betting) return;
        if (gm.currentBet > 0) SfxManager.Play(Sfx.Clear);
        gm.currentBet = 0;
        ui.RefreshBet();
    }

    internal void Deal()
    {
        if (phase != Phase.Betting || gm.currentBet <= 0) return;
        phase = Phase.Player;
        if (gm.playerDeck.GetCardsRemaining() == 0) gm.playerDeck.InitializeDeck();
        if (gm.enemyDeck.GetCardsRemaining() == 0) gm.enemyDeck.InitializeDeck();

        gm.tempScoreBonus = 0;
        gm.tempDamageMultiplier = 1f;
        gm.Modifiers.Clear();
        gm.tempBlock = 0;
        gm.hasPlayerHit = false;
        // Mở nút trước khi áp dụng Silence Lock và các hiệu ứng đầu ván.
        ui.ShowPlayerTurn();
        SfxManager.Play(Sfx.Deal);
        if (ability != null) ability.OnRoundStart(gm);

        DrawPlayerCard();
        DrawDealerCard();
        DrawPlayerCard();
        DrawDealerCard(hidden: true);
        ui.ShowPlayerScore();
        ui.ShowDealerScore(revealed: false);

        if (CalculateScore(gm.playerHand) == 21)
        {
            ui.RevealHoleCard();
            gm.ResolveCombat(false);
        }
    }

    private void DrawPlayerCard()
    {
        CardData card = gm.playerDeck.GetNextCard();
        if (card == null) return;
        gm.playerHand.Add(card);
        ui.ShowCard(card, gm.playerHandArea, false);
    }

    private void DrawDealerCard(bool hidden = false)
    {
        CardData card = gm.enemyDeck.GetNextCard();
        if (card == null) return;
        gm.dealerHand.Add(card);
        ui.ShowCard(card, gm.dealerHandArea, hidden);
    }

    internal int CalculateScore(List<CardData> hand)
    {
        int bonus = 0;
        if (hand == gm.playerHand)
        {
            bonus = gm.tempScoreBonus;
            var hero = gm.GetCurrentHero();
            if (hero != null && hero.passiveType == HeroPassiveType.ScorePlusOne) bonus++;
        }
        return CombatResolver.CalculateScore(hand, bonus, hand == gm.dealerHand ? ability : null);
    }

    internal void Hit()
    {
        if (!IsPlayerTurn || !gm.hitButton.interactable) return;
        gm.hasPlayerHit = true;
        gm.doubleButton.interactable = false;
        DrawHitCard();

        // Hypno chỉ kích hoạt từ HIT chủ động, sau khi kiểm tra Quắc và Ngũ Linh.
        if (IsPlayerTurn && ability != null) ability.OnPlayerHit(gm);
    }

    internal void DrawExtraCard()
    {
        if (!IsPlayerTurn) return;
        ui.Notify("RÚT DÍNH BÀI");
        DrawHitCard();
    }

    private void DrawHitCard()
    {
        SfxManager.Play(Sfx.Draw);
        DrawPlayerCard();
        ui.ShowPlayerScore();
        if (CalculateScore(gm.playerHand) > 21)
        {
            gm.ResolveCombat(true);
            return;
        }

        foreach (var buff in gm.player.activeBuffs)
        {
            buff.data.OnPostPlayerHit(gm, buff.level);
            if (!IsPlayerTurn) return;
        }
    }

    internal void Double()
    {
        if (!IsPlayerTurn || !gm.doubleButton.interactable || gm.player.CurrentHP < gm.currentBet * 2) return;
        EndPlayerTurn();
        gm.currentBet *= 2;
        doubled = true;
        SfxManager.Play(Sfx.Double);
        ui.ShowDamage();
        DrawPlayerCard();
        ui.ShowPlayerScore();

        if (CalculateScore(gm.playerHand) > 21) gm.After(0.5f, ResolveDoubleBust);
        else gm.After(1f, BeginDealerTurn);
    }

    private void ResolveDoubleBust()
    {
        if (phase == Phase.Dealer) gm.ResolveCombat(true);
    }

    internal void Stand()
    {
        if (!IsPlayerTurn || !gm.standButton.interactable) return;
        SfxManager.Play(Sfx.Stand);
        EndPlayerTurn();
        BeginDealerTurn();
    }

    private void EndPlayerTurn()
    {
        phase = Phase.Dealer;
        gm.hasPlayerHit = true;
        ui.LockActions();
    }

    private void BeginDealerTurn()
    {
        if (phase != Phase.Dealer) return;
        ui.RevealHoleCard();
        gm.After(0.5f, PlayDealerHand);
    }

    private void PlayDealerHand()
    {
        if (phase != Phase.Dealer) return;
        if (ability == null || !ability.OnDealerTurnStop(gm))
        {
            for (int draws = 0; draws < 20 && CalculateScore(gm.dealerHand) < 17; draws++)
            {
                if (gm.enemyDeck.GetCardsRemaining() <= 0) break;
                DrawDealerCard();
                SfxManager.Play(Sfx.Draw);
                ui.ShowDealerScore(revealed: true);
            }
        }
        gm.ResolveCombat(false);
    }

    internal bool TryResolve(bool playerBusted, out CombatResolver.Result result, out CombatEffectRecorder log)
    {
        result = default;
        log = null;
        if (!IsPlayerTurn && phase != Phase.Dealer) return false;
        phase = Phase.Resolving;
        ui.LockActions();

        log = new CombatEffectRecorder();
        result = CombatResolver.Resolve(gm, ability, playerBusted, doubled, log);
        return true;
    }

    internal void ApplyImpact(CombatResolver.Result result, bool playerBusted)
    {
        if (phase != Phase.Resolving) return;
        phase = Phase.Impact;
        ui.ShowCombatResult(result, playerBusted);
        if (result.Outcome == CombatResolver.Outcome.Win)
        {
            gm.enemy.TakeDamage(result.Damage);
        }
        else if (result.Outcome == CombatResolver.Outcome.Loss)
        {
            if (ability != null) ability.OnDamageResolved(gm, result.Damage);
            gm.player.TakeDamage(result.Damage);
            if (result.Damage > 0 && ability != null) ability.OnEnemyDealsDamage(gm);
        }

        gm.playerDeck.AddToDiscardPile(gm.playerHand);
        gm.enemyDeck.AddToDiscardPile(gm.dealerHand);
    }

    internal void RedrawPlayerHand()
    {
        gm.playerDeck.AddToDiscardPile(gm.playerHand);
        BattleUI.ClearCards(gm.playerHandArea);
        gm.playerHand.Clear();
        DrawPlayerCard();
        DrawPlayerCard();
        ui.ShowPlayerScore();
        ui.Notify("ĐẢO NGƯỢC THỜI GIAN!");
    }
}
