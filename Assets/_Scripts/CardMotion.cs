using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// One scaled clock for movement, score reveals and sound. Space finishes the current action.
internal sealed class CardMotion
{
    private readonly GameManager gm;
    private readonly BattleUI ui;
    private readonly DeckTracker tracker;
    internal DeckTracker Tracker => tracker;
    private RectTransform hidden;
    private bool skip;
    internal bool Hidden => hidden;

    internal CardMotion(GameManager game, BattleUI battle, RoundController round)
    {
        gm = game;
        ui = battle;
        tracker = DeckTracker.Attach(game,round);
        // Take over centering from HorizontalLayoutGroup so it cannot snap cards mid-flight.
        foreach (var area in new[]{game.playerHandArea,game.dealerHandArea})
            if (area && area.TryGetComponent<HorizontalLayoutGroup>(out var layout)) layout.enabled = false;
    }

    internal void Begin()
    {
        skip = false;
        if (tracker) tracker.Busy(true);
    }

    internal void End()
    {
        if (tracker) tracker.Busy(false);
    }

    internal void Caption(string message)
    {
        if (tracker) tracker.Caption(message);
    }

    internal IEnumerator Wait(float seconds) => Animate(seconds,null);

    private IEnumerator Animate(float seconds,Action<float> render)
    {
        float t = 0;
        while (tracker && !skip && t<1)
        {
            if (Time.timeScale > 0)
            {
                if (Input.GetKeyDown(KeyCode.Space)) { skip = true; break; }
                render?.Invoke(t);
                t += Time.deltaTime * CombatSettings.Speed / seconds;
            }
            yield return null;
        }
        render?.Invoke(1);
    }

    private static float Ease(float t) => 1-Mathf.Pow(1-t,3);

    internal IEnumerator Draw(bool player,bool faceDown,float duration)
    {
        var deck = player ? gm.playerDeck : gm.enemyDeck;

        if (deck.GetCardsRemaining()==0) yield break;
        if (deck.drawPile.Count==0 && tracker)
        {
            if (!skip) SfxManager.Play(Sfx.Deal);
            yield return Animate(.43f,tracker.Shuffle);
        }

        var card = deck.GetNextCard();
        if (!card) yield break;
        yield return DealCard(card,player,faceDown,duration);
    }

    internal IEnumerator DealCard(CardData card,bool player,bool faceDown,float duration)
    {
        var area = player ? gm.playerHandArea : gm.dealerHandArea;
        (player ? gm.playerHand : gm.dealerHand).Add(card);
        if (tracker) tracker.Refresh();
        var view = ui.ShowCard(card,area,true);
        if (faceDown) hidden = view;
        if (!skip) SfxManager.Play(Sfx.Draw);
        int count = area.childCount;
        float width = view.rect.width;
        float span = tracker ? tracker.HandWidth / area.localScale.x : 3100;
        float gap = Mathf.Min(width+20,(span-width)/Mathf.Max(1,count-1));
        var starts = new Vector2[count];
        for (int i=0;i<count-1;i++) starts[i] = ((RectTransform)area.GetChild(i)).anchoredPosition;
        Vector2 origin = tracker ? area.InverseTransformPoint(tracker.DrawPoint) : Vector3.zero;
        Vector2 end = Vector2.right*(gap*(count-1)*.5f);
        bool shown = faceDown;
        yield return Animate(duration,t=>{
            float p = Ease(t);
            for (int i=0;i<count-1;i++)
            {
                var old = (RectTransform)area.GetChild(i);
                old.anchoredPosition = Vector2.Lerp(starts[i],Vector2.right*(i*gap-end.x),p);
            }
            view.anchoredPosition = Vector2.Lerp(origin,end,p)+Vector2.up*(170*Mathf.Sin(t*Mathf.PI));
            view.localRotation = Quaternion.Euler(0,0,-14*(1-p));
            float flip = faceDown ? 1 : Mathf.Abs(Mathf.Cos(t*Mathf.PI));
            view.localScale = new Vector3(flip,1,1)*Mathf.Lerp(.56f,1,p);
            if (!shown && t>=.5f)
            {
                shown = true;
                ui.SetCardFace(view.gameObject,card,false);
            }
        });
        if (player) ui.ShowPlayerScore();
        else ui.ShowDealerScore(!faceDown && gm.dealerHand.Count>1);
    }

    internal IEnumerator Reveal()
    {
        if (!hidden || gm.dealerHand.Count<2) yield break;
        var view = hidden;
        bool flipped = false;
        yield return Animate(.38f,t=>{
            view.localScale = new Vector3(Mathf.Abs(Mathf.Cos(Mathf.PI*t)),1,1)*(1+.09f*Mathf.Sin(Mathf.PI*t));
            if (flipped || t<.5f) return;
            flipped = true;
            ui.SetCardFace(view.gameObject,gm.dealerHand[1],false);
            if (!skip) SfxManager.Play(Sfx.Flip);
            ui.ShowDealerScore(true);
        });
        hidden = null;
    }

    internal IEnumerator Collect(bool playerOnly)
    {
        var cards = new List<RectTransform>();
        foreach (RectTransform card in gm.playerHandArea) cards.Add(card);
        if (!playerOnly)
            foreach (RectTransform card in gm.dealerHandArea) cards.Add(card);
        if (cards.Count==0) yield break;
        var origins = cards.ConvertAll(c=>c.position);
        var target = tracker ? tracker.DiscardPoint : Vector3.zero;
        if (!skip) SfxManager.Play(Sfx.Clear);
        yield return Animate(.37f,t=>{
            for (int i=0;i<cards.Count;i++)
            {
                var c = cards[i];
                float u = Mathf.Clamp01(t*1.36f-.36f*i/Mathf.Max(1,cards.Count-1));
                c.position = Vector3.Lerp(origins[i],target,u*u);
                c.localScale = Vector3.one*Mathf.Lerp(1,.53f,u);
                c.localRotation = Quaternion.Euler(0,0,12*u);
            }
        });
        foreach (var c in cards)
        {
            // Destroy is deferred. Detach now so Hourglass can deal again in this frame.
            c.gameObject.SetActive(false);
            c.SetParent(null,false);
            UnityEngine.Object.Destroy(c.gameObject);
        }
        if (gm.scoreText) gm.scoreText.text = "";
        if (!playerOnly && gm.enemyScoreText) gm.enemyScoreText.text = "";
    }
}
