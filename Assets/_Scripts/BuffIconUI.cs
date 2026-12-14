using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class BuffIconUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    internal Action ShowTip, HideTip;
    private Tween delay;

    public void OnPointerEnter(PointerEventData e)
    {
        Scale(1.1f);
        if (ShowTip != null)
            delay = DOVirtual.DelayedCall(.15f, () => ShowTip?.Invoke());
    }

    public void OnPointerExit(PointerEventData e)
    {
        delay?.Kill();
        HideTip?.Invoke();
        Scale(1);
    }

    private void Scale(float target)
    {
        transform.DOKill();
        transform.DOScale(target, .13f).SetUpdate(true);
    }

    internal void Pulse(bool upgrade)
    {
        transform.DOKill();
        transform.localScale = Vector3.one * (upgrade ? 1.32f : .3f);
        transform.DOScale(1, .38f).SetEase(Ease.OutBack);
    }

    private void OnDisable()
    {
        delay?.Kill();
        transform.DOKill();
        transform.localScale = Vector3.one;
    }
}
