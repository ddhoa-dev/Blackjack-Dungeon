using UnityEngine;

// Snapshot both final hands at resolution. Only the player receives the combined effects.
internal struct CardEffects
{
    internal int Heal, Gold, Attack, Block;
    internal Sprite Heart, Diamond, Spade, Club;
    internal static CardEffects Read(GameManager gm)
    {
        var result=new CardEffects();
        var deck=gm.playerDeck;
        if(!deck || !deck.Forge) return result;
        int percent=0;
        foreach(var c in gm.playerHand) Add(c);
        foreach(var c in gm.dealerHand) Add(c);

        void Add(CardData c)
        {
            if(c.Tier==0) return;
            var t=deck.Forge.At(c.Tier);
            switch(c.Suit)
            {
                case CardSuit.Heart: result.Heart=c.cardImage; result.Heal+=t.heal; percent+=t.healPercent; break;
                case CardSuit.Diamond: result.Diamond=c.cardImage; result.Gold+=t.gold; break;
                case CardSuit.Club: result.Club=c.cardImage; result.Block+=t.block; break;
                case CardSuit.Spade: result.Spade=c.cardImage; result.Attack+=t.attack; break;
            }
        }
        result.Heal+=Mathf.RoundToInt(gm.currentBet*(percent/100f));
        result.Gold=Mathf.Clamp(result.Gold,0,Mathf.Max(0,deck.Forge.goldLimit-deck.GoldThisLevel));
        result.Block=Mathf.Min(deck.Forge.blockLimit,result.Block);
        return result;
    }

    internal int Scale(int amount,bool win,CombatEffectRecorder log)
    {
        int rate=win?Attack:-Block;
        if(rate==0) return amount;
        int final=(int)System.Math.Min(int.MaxValue,System.Math.Round(amount*(100d+rate)/100d));
        log.Record(amount,final,win?$"Bích +{Attack}%":$"Chuồn -{Block}%",win?Spade:Club,suit:win?CardSuit.Spade:CardSuit.Club);
        return final;
    }

    internal void Pay(GameManager gm,bool win)
    {
        if(Gold>0)
        {
            gm.playerDeck.GoldThisLevel+=Gold;
            gm.player.AddGold(Gold);
            gm.Animation?.CardReward(Diamond,"Rô",$"+{Gold}g",false);
        }
        int hp=Mathf.Min(Heal,gm.player.maxHP-gm.player.CurrentHP);
        if(win && Heal>0)
        {
            gm.player.Heal(Heal);
            if(hp>0) gm.Animation?.CardReward(Heart,"Cơ",$"+{hp} HP",true);
        }
    }
}
