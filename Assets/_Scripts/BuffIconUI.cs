using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class BuffIconUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    internal Action ShowTip, HideTip;
    private Tween delay, animationTween;

    public void OnPointerEnter(PointerEventData e)
    {
        var button = GetComponent<Button>();
        if (!button.IsInteractable()) return;
        Scale(ShowTip == null ? 1.06f : 1.015f);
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
        animationTween?.Kill();
        animationTween = transform.DOScale(target, .13f).SetUpdate(true);
    }

    internal void Pulse(bool upgrade)
    {
        animationTween?.Kill();
        transform.localScale = Vector3.one;
        animationTween = transform.DOPunchScale(Vector3.one * (upgrade ? .055f : .035f), .38f, 2);
    }

    private void OnDisable()
    {
        delay?.Kill();
        animationTween?.Kill();
        transform.localScale = Vector3.one;
    }
}
