using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
[DisallowMultipleComponent]
public sealed class ButtonSfx : MonoBehaviour
{
    private void Start() => GetComponent<Button>().onClick.AddListener(RequestClick);

    private static void RequestClick()
    {
        if (AudioManager.instance) AudioManager.instance.Effects.RequestClick();
    }
}
