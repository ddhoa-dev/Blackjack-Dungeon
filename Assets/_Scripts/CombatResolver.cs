using System.Collections.Generic;
using UnityEngine;

internal static class CombatResolver
{
    internal enum Outcome { Win, Loss, Push }

    internal readonly struct Result
    {
        public readonly Outcome Outcome;
        public readonly int Damage, SpentTenths, Blocked;
        public readonly bool Blackjack;

        internal readonly CardEffects Cards;

        public Result(Outcome outcome, int damage, bool blackjack = false, CardEffects cards = default, int spentTenths = 0, int blocked = 0)
        {
            Outcome = outcome;
            Damage = damage;
            Blackjack = blackjack;
            Cards = cards;
            SpentTenths = spentTenths;
            Blocked = blocked;
        }
    }

    internal static int CalculateScore(IReadOnlyList<CardData> hand, int bonus, EnemyAbilityData dealerAbility)
    {
        int score = 0;
        int aces = 0;
        for (int i = 0; i < hand.Count; i++)
        {
            CardData card = hand[i];
            score += card.value;
            if (card.cardName.Contains("Ace") || card.value == 11) aces++;
        }

        // Giữ thứ tự cộng điểm của Hero, Item và Dealer trước khi hạ Ace từ 11 xuống 1.
        score += bonus;
        if (dealerAbility != null) score += dealerAbility.OnCalculateScoreBonus(score);
        while (score > 21 && aces > 0)
        {
            score -= 10;
            aces--;
        }
        return score;
    }

    // Resolve once. Playback reads the deltas without rolling again.
    internal static Result Resolve(GameManager gm, EnemyAbilityData ability, bool playerBusted, bool isDouble, CombatEffectRecorder log = null)
    {
        log ??= new CombatEffectRecorder();
        int playerScore = gm.CalculateScore(gm.playerHand);
        int dealerScore = gm.CalculateScore(gm.dealerHand);

        var cards=CardEffects.Read(gm);
        if (!playerBusted)
        {
            if (gm.isInstantWin || dealerScore > 21 || playerScore > dealerScore)
            {
                bool blackjack = playerScore == 21 && gm.playerHand.Count == 2;
                int damage = blackjack ? Mathf.RoundToInt(gm.currentBet * 1.5f) : gm.currentBet;
                if (blackjack) log.Record(gm.currentBet, damage, "BLACKJACK");
                damage=cards.Scale(damage,true,log);
                int spent = gm.player.Spendable(gm.currentBet);
                damage = PlayerDamage(gm, ability, damage, playerScore, isDouble, log, spent);
                return new Result(Outcome.Win, damage, blackjack, cards, spent);
            }
            if (playerScore == dealerScore) return new Result(Outcome.Push, 0,false,cards);
        }

        int incoming = DealerDamage(gm, ability, dealerScore, log, cards, out int blocked);
        return new Result(Outcome.Loss, incoming, false, cards, blocked: blocked);
    }

    private static int PlayerDamage(GameManager gm, EnemyAbilityData ability, int damage, int score,
        bool isDouble, CombatEffectRecorder log, int spent)
    {
        damage = gm.player.CalculateFinalOutgoingDamage(damage, score, isDouble, log);
        damage = gm.Modifiers.Apply(damage, gm.tempDamageMultiplier, log);
        foreach (var buff in gm.player.activeBuffs)
        {
            int before = damage;
            damage = buff.data.ModifyPlayerDamage(damage, gm, buff.level);
            log.Record(before,damage,buff);
        }
        if (spent > 0 && gm.player.OverhealBuff is RuntimeBuff charge)
        {
            int before = damage;
            int bonus = Buff_Overheal.Damage(spent, charge.level, gm.enemy.maxHP);
            damage = (int)System.Math.Min(int.MaxValue, (long)damage + bonus);
            log.Record(before, damage, charge);
        }
        if (ability != null)
        {
            int before = damage;
            damage = ability.OnCalculateDamage(damage, score);
            damage = ability.OnModifyIncomingDamage(damage, gm);
            EnemyStep(gm,ability,log,before,damage);
        }
        return damage;
    }

    private static int DealerDamage(GameManager gm, EnemyAbilityData ability, int score, CombatEffectRecorder log, CardEffects cards, out int blocked)
    {
        int damage = gm.player.CalculateFinalIncomingDamage(cards.Scale(gm.currentBet,false,log), score, log);
        // Count only player defenses. Rune, Vampire and Skeleton cannot generate block.
        blocked = gm.currentBet - damage;
        damage = gm.Modifiers.Apply(damage, gm.tempDamageMultiplier, log);
        if (gm.tempBlock > 0)
        {
            int before = damage;
            damage = Mathf.Max(0, damage - gm.tempBlock);
            blocked += before - damage;
            var shield = gm.Modifiers.Shield;
            log.Record(before,damage,shield ? shield.itemName : "Lá chắn", shield ? shield.icon : null);
        }
        blocked = Mathf.Clamp(blocked, 0, gm.currentBet);
        if (ability == null) return damage;
        int final = ability.OnModifyOutgoingDamage(damage, gm);
        EnemyStep(gm,ability,log,damage,final);
        return final;
    }

    private static void EnemyStep(GameManager gm, EnemyAbilityData ability, CombatEffectRecorder log, int before, int after)
    {
        string title = ability switch {
            Ability_Vampire => "Hút máu",
            Ability_Skeleton => "Cú đánh tử thần",
            Ability_Slime => "Da nhớt",
            Ability_IronDefense => "Giáp sắt",
            _ => "Nội tại địch"
        };
        log.Record(before,after,title,gm.enemy.portraitImage ? gm.enemy.portraitImage.sprite : null,enemy:true);
    }
}
