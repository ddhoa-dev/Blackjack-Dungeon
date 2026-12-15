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
    private bool doubled, rescued;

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
        gm.Modifiers.Clear();
        phase = Phase.Betting;
        gm.isInstantWin = false;
        gm.playerHand.Clear();
        gm.dealerHand.Clear();
        gm.currentBet = 0;
        doubled = rescued = false;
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
        gm.Modifiers.LockBet(gm.player);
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

    private int PlayerBonus()
    {
        var hero = gm.GetCurrentHero();
        return gm.tempScoreBonus + (hero != null && hero.passiveType == HeroPassiveType.ScorePlusOne ? 1 : 0);
    }

    internal int CalculateScore(List<CardData> hand) =>
        CombatResolver.CalculateScore(hand, hand == gm.playerHand ? PlayerBonus() : 0,
            hand == gm.dealerHand ? ability : null);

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
        yield return OfferRescue();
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
            yield return OfferRescue();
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
        gm.player.SpendOverheal(result.SpentTenths);
        result.Cards.Pay(gm,result.Outcome==CombatResolver.Outcome.Win);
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

    // After impact and enemy healing, before collecting the hand or checking for revival.
    internal void Reflect(CombatResolver.Result result)
    {
        if (phase != Phase.Impact || result.Outcome != CombatResolver.Outcome.Loss ||
            result.Blocked <= 0 || gm.player.CurrentHP <= 0 || gm.enemy.CurrentHP <= 0) return;
        var buff = gm.player.activeBuffs.Find(b => b.data is Buff_Thorns);
        if (buff == null) return;
        int damage = Buff_Thorns.Reflect(result.Blocked, buff.level, gm.enemy.maxHP);
        if (ability != null)
        {
            damage = ability.OnCalculateDamage(damage, gm.CalculateScore(gm.playerHand));
            damage = ability.OnModifyIncomingDamage(damage, gm);
        }
        if (damage <= 0) return;
        gm.enemy.TakeDamage(damage);
        gm.Animation.Thorns(buff, damage);
    }

    private IEnumerator OfferRescue()
    {
        int score = CalculateScore(gm.playerHand);
        if (rescued || score < 22 || score > 23 || !motion.Tracker) yield break;
        var potion = gm.player.inventory.Find(i => i is Item_ScoreModifier mod && mod.scoreModifier == -2);
        if (!potion) yield break;

        bool use = false;
        yield return motion.Tracker.ChooseRescue(potion,score,answer => use = answer);
        if (use && gm.player.inventory.Contains(potion) && potion.OnUse(gm))
        {
            rescued = true;
            gm.ConsumeItem(potion);
        }
    }

    internal void RedrawPlayerHand()
    {
        if (!IsPlayerTurn || gm.playerDeck.GetCardsRemaining() < 2) return;
        gm.StartCoroutine(Redraw());
    }

    private IEnumerator Redraw()
    {
        bool hit = gm.hitButton.interactable, twice = gm.doubleButton.interactable;
        phase = Phase.Drawing;
        ui.LockActions();
        if (gm.inventoryUI) gm.inventoryUI.CloseInventory();
        motion.Begin();

        // Keep both hands out of the discard pile until the choice is final.
        var deck = gm.playerDeck;
        var preview = new List<CardData> { deck.GetNextCard(), deck.GetNextCard() };
        bool replace = true;
        if (motion.Tracker)
        {
            motion.Tracker.Refresh();
            int score = CombatResolver.CalculateScore(preview,PlayerBonus(),null);
            yield return motion.Tracker.ChooseHand(preview,score,answer => replace = answer);
        }
        if (replace)
        {
            yield return motion.Collect(true);
            deck.AddToDiscardPile(gm.playerHand);
            gm.playerHand.Clear();
            foreach (var card in preview)
                yield return motion.DealCard(card,true,false,.25f);
        }
        else deck.AddToDiscardPile(preview);

        motion.End();
        phase = Phase.Player;
        gm.hitButton.interactable = hit;
        gm.standButton.interactable = true;
        gm.doubleButton.interactable = twice;
        ui.Notify(replace ? "ĐÃ ĐỔI BÀI" : "GIỮ BÀI CŨ");
    }
}
