using TMPro;
using UnityEngine;
using static BuffView;

internal static class CombatSettings
{
    private const string SpeedKey = "Combat.Speed";
    private const string ShakeKey = "Combat.Shake";
    internal static int Speed { get; private set; } = LoadSpeed();
    internal static bool Shake { get; private set; } = PlayerPrefs.GetInt(ShakeKey,1) != 0;

    private static int LoadSpeed()
    {
        int speed = PlayerPrefs.GetInt(SpeedKey,1);
        return speed == 2 || speed == 4 ? speed : 1;
    }

    internal static void Bind(GameObject panel)
    {
        var parent = panel.transform;
        var title = parent.Find("Title");
        if (!title || !title.TryGetComponent<TextMeshProUGUI>(out var text)) return;
        text.text = "SETTINGS";
        var ui = new BuffView(text.font,null);
        var speed = Frame(parent,"Combat speed",-228,-247,425,62);
        var shake = Frame(parent,"Impact shake",228,-247,425,62);
        var speedLabel = ui.Label(speed,"",0,0,396,55,31,Gold);
        var shakeLabel = ui.Label(shake,"",0,0,396,55,31,Gold);
        void Refresh()
        {
            speedLabel.text = $"Tốc độ hiệu ứng   x{Speed}";
            shakeLabel.text = Shake ? "Rung khi trúng đòn   BẬT" : "Rung khi trúng đòn   TẮT";
        }
        Button(speed,() => {
            Speed = Speed == 4 ? 1 : Speed * 2;
            PlayerPrefs.SetInt(SpeedKey,Speed);
            Refresh();
        });
        Button(shake,() => {
            Shake = !Shake;
            PlayerPrefs.SetInt(ShakeKey,Shake ? 1 : 0);
            Refresh();
        });
        Refresh();
    }
}
