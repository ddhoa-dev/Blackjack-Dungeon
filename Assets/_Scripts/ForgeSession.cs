using System.Collections.Generic;
using UnityEngine;

internal enum ForgeAction { Upgrade, Destroy, Convert }

// One session per cleared elite. Quotes never mutate the deck.
internal sealed class ForgeSession
{
    internal readonly ForgeConfig Config;
    internal readonly DeckManager Deck;
    internal readonly CharacterBase Player;
    internal int Points { get; private set; }
    internal bool Crafted { get; private set; }
    readonly HashSet<CardData> upgraded = new();
    internal int DestroyPrice => Config.DestroyPrice(Deck.Removed);

    internal ForgeSession(DeckManager deck, CharacterBase player)
    {
        Deck=deck;
        Player=player;
        Config=deck.Forge;
        Points=Config.points;
    }

    internal int Cost(ForgeAction mode,CardData card) => mode switch {
        ForgeAction.Upgrade => Config.At(card.Tier+1).price,
        ForgeAction.Destroy => DestroyPrice,
        _ => Config.At(card.Tier).conversion
    };

    internal bool CanUpgrade(CardData c) => c.Tier<3 && !upgraded.Contains(c) && Config.At(c.Tier+1).points<=Points;

    internal string Quote(ForgeAction mode,Dictionary<CardData,CardSuit> changes,out int gold,out int points,out int refund)
    {
        gold=points=refund=0;
        if(mode!=ForgeAction.Upgrade && Crafted) return "Đã dùng lượt chế tác";
        if(changes.Count==0) return "Chọn lá trên bàn";
        if(mode==ForgeAction.Destroy && (changes.Count!=1 || Deck.Cards.Count<=Config.minCards))
            return $"Phải giữ ít nhất {Config.minCards} lá";
        if(mode==ForgeAction.Convert && changes.Count>Config.conversions) return "Quá số lá được đổi";
        foreach(var pair in changes)
        {
            var c=pair.Key;
            if(!c || !Deck.Cards.Contains(c)) return "Lá không hợp lệ";
            if(mode==ForgeAction.Upgrade)
            {
                if(!CanUpgrade(c)) return "Không thể rèn thêm lá này";
                points+=Config.At(c.Tier+1).points;
                if(c.Suit==CardSuit.Diamond && c.Tier==0)
                    refund+=Mathf.Clamp(Config.diamondBronzeRefund,0,Config.bronze.price);
            }
            if(mode==ForgeAction.Convert)
            {
                if((uint)pair.Value>3 || c.Suit==pair.Value) return "Chọn chất mới";
                int count=0;
                foreach(var other in Deck.Cards)
                    if(other.Rank==c.Rank && (changes.TryGetValue(other,out var suit)?suit:other.Suit)==pair.Value) count++;
                if(count>Config.copies) return $"Tối đa {Config.copies} bản cùng hạng và chất";
            }
            gold+=Cost(mode,c);
        }
        if(points>Points) return "Không đủ điểm rèn";
        return gold>Player.currentGold ? $"Thiếu {gold-Player.currentGold}g" : null;
    }

    internal bool Apply(ForgeAction mode,Dictionary<CardData,CardSuit> changes)
    {
        // Require the full upfront price, then settle the refund in the same wallet update.
        if(Quote(mode,changes,out int gold,out int points,out int refund)!=null) return false;
        foreach(var pair in changes)
        {
            var c=pair.Key;
            switch(mode)
            {
                case ForgeAction.Destroy:
                    Deck.RemoveCard(c);
                    break;
                case ForgeAction.Upgrade:
                    upgraded.Add(c);
                    c.SetFace(Config,c.Suit,c.Tier+1);
                    break;
                case ForgeAction.Convert:
                    c.SetFace(Config,pair.Value,c.Tier);
                    break;
            }
        }
        Points-=points;
        if(mode!=ForgeAction.Upgrade) Crafted=true;
        Player.AddGold(refund-gold);
        return true;
    }
}
