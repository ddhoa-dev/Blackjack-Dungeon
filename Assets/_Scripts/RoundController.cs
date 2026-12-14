using System.Collections;
using System.Collections.Generic;

// Quản lý đúng một ván từ đặt cược đến khi trả bài vào discard pile.
internal sealed class RoundController
{
    private enum Phase { Inactive, Betting, Drawing, Player, Dealer, Resolving, Impact, Between }

    private readonly GameManager gm;
    private readonly BattleUI ui;
    private readonly CardMotion motion;
    private Phase phase;
    private EnemyAbilityData ability;
    private bool doubled;

    internal RoundController(GameManager gm, BattleUI ui)
    {
        this.gm = gm;
        this.ui = ui;
        motion = new CardMotion(gm,ui,this);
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
        if (DeckTracker.Visible || phase != Phase.Betting || amount <= 0 || amount > gm.player.CurrentHP - gm.currentBet) return;
        gm.currentBet += amount;
        SfxManager.Play(Sfx.Chip);
        ui.RefreshBet(animate: true);
    }

    internal void ClearBet()
    {
        if (DeckTracker.Visible || phase != Phase.Betting) return;
        if (gm.currentBet > 0) SfxManager.Play(Sfx.Clear);
        gm.currentBet = 0;
        ui.RefreshBet();
    }

    internal bool ShowPiles => phase != Phase.Inactive &&
        (phase != Phase.Between || (gm.player.CurrentHP > 0 && gm.enemy.CurrentHP > 0));

    internal void Deal()
    {
        if (phase != Phase.Betting || gm.currentBet <= 0 || DeckTracker.Visible) return;
        phase = Phase.Drawing;
        if (gm.playerDeck.GetCardsRemaining() == 0) gm.playerDeck.InitializeDeck();
        if (gm.enemyDeck.GetCardsRemaining() == 0) gm.enemyDeck.InitializeDeck();
        gm.tempScoreBonus = 0;
        gm.tempDamageMultiplier = 1f;
        gm.Modifiers.Clear();
        gm.tempBlock = 0;
        gm.hasPlayerHit = false;
        ui.SetPanels(false,true);
        ui.LockActions();
        gm.StartCoroutine(Opening());
    }

    private IEnumerator Opening()
    {
        motion.Begin();
        SfxManager.Play(Sfx.Deal);
        for (int i=0;i<4;i++)
            yield return motion.Draw(i%2==0,i==3,.21f);
        motion.End();
        phase = Phase.Player;
        ui.ShowPlayerTurn();
        if (ability != null) ability.OnRoundStart(gm);
        if (CalculateScore(gm.playerHand) == 21) gm.ResolveCombat(false);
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
        if (!IsPlayerTurn || !gm.hitButton.interactable || DeckTracker.Visible) return;
        gm.hasPlayerHit = true;
        gm.doubleButton.interactable = false;
        gm.StartCoroutine(HitSequence(true));
    }

    internal void DrawExtraCard()
    {
        if (IsPlayerTurn) gm.StartCoroutine(HitSequence(false));
    }

    private IEnumerator HitSequence(bool manual)
    {
        phase = Phase.Drawing;
        ui.LockActions();
        motion.Begin();
        if (!manual) ui.Notify("RÚT DÍNH BÀI");
        yield return motion.Draw(true,false,.32f);
        motion.End();
        phase = Phase.Player;
        if (CalculateScore(gm.playerHand) > 21)
        {
            gm.ResolveCombat(true);
            yield break;
        }
        foreach (var buff in gm.player.activeBuffs)
        {
            buff.data.OnPostPlayerHit(gm,buff.level);
            if (!IsPlayerTurn) yield break;
        }
        if (manual && ability != null) ability.OnPlayerHit(gm);
        if (!IsPlayerTurn) yield break;
        gm.hitButton.interactable = gm.playerDeck.GetCardsRemaining() > 0;
        gm.standButton.interactable = true;
    }

    internal void Double()
    {
        if (!IsPlayerTurn || DeckTracker.Visible || !gm.doubleButton.interactable || gm.player.CurrentHP < gm.currentBet*2) return;
        doubled = true;
        gm.currentBet *= 2;
        ui.ShowDamage();
        EndPlayerTurn();
    }

    internal void Stand()
    {
        if (!IsPlayerTurn || DeckTracker.Visible || !gm.standButton.interactable) return;
        EndPlayerTurn();
    }

    private void EndPlayerTurn()
    {
        phase = Phase.Dealer;
        gm.hasPlayerHit = true;
        ui.LockActions();
        gm.StartCoroutine(DealerSequence());
    }

    private IEnumerator DealerSequence()
    {
        motion.Begin();
        SfxManager.Play(doubled ? Sfx.Double : Sfx.Stand);
        if (doubled)
        {
            motion.Caption("DOUBLE   ×2");
            yield return motion.Draw(true,false,.34f);
            if (CalculateScore(gm.playerHand)>21)
            {
                motion.End();
                gm.ResolveCombat(true);
                yield break;
            }
        }
        else
        {
            motion.Caption("STAND");
            yield return motion.Wait(.19f);
        }
        motion.Caption("LƯỢT DEALER");
        yield return motion.Wait(.18f);
        yield return motion.Reveal();
        if (ability == null || !ability.OnDealerTurnStop(gm))
        {
            for (int draws=0; draws<20 && CalculateScore(gm.dealerHand)<17; draws++)
            {
                if (gm.enemyDeck.GetCardsRemaining()<=0) break;
                yield return motion.Wait(.28f);
                yield return motion.Draw(false,false,.31f);
            }
        }
        yield return motion.Wait(.3f);
        motion.End();
        gm.ResolveCombat(false);
    }

    internal IEnumerator RevealRemaining()
    {
        if (!motion.Hidden) yield break;
        motion.Begin();
        yield return motion.Reveal();
        motion.End();
    }

    internal IEnumerator Collect()
    {
        motion.Begin();
        yield return motion.Collect(false);
        gm.playerDeck.AddToDiscardPile(gm.playerHand);
        gm.enemyDeck.AddToDiscardPile(gm.dealerHand);
        motion.End();
        phase = Phase.Between;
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
    }

    internal void RedrawPlayerHand()
    {
        if (!IsPlayerTurn) return;
        gm.StartCoroutine(Redraw());
    }

    private IEnumerator Redraw()
    {
        bool hit = gm.hitButton.interactable, twice = gm.doubleButton.interactable;
        phase = Phase.Drawing;
        ui.LockActions();
        motion.Begin();
        yield return motion.Collect(true);
        gm.playerDeck.AddToDiscardPile(gm.playerHand);
        gm.playerHand.Clear();
        yield return motion.Draw(true,false,.25f);
        yield return motion.Draw(true,false,.25f);
        motion.End();
        phase = Phase.Player;
        gm.hitButton.interactable = hit;
        gm.standButton.interactable = true;
        gm.doubleButton.interactable = twice;
        ui.Notify("ĐẢO NGƯỢC THỜI GIAN!");
    }
}
