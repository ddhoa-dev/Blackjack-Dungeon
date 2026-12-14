using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingsManager : MonoBehaviour
{
    public GameObject settingsPanel;
    public Slider volumeSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public string mainMenuSceneName = "MainMenu";

    private bool isPaused;
    private float previousTimeScale;
    private float nextPreview;
    private GameObject backdrop;

    private void Start()
    {
        settingsPanel.SetActive(false);
        CombatSettings.Bind(settingsPanel);
        var audio = AudioManager.instance;
        if (!audio) return;

        Bind(volumeSlider, "Master", audio.MasterVolume, SetVolume);
        Bind(musicSlider, "Music", audio.MusicVolume, audio.SetVolume);
        Bind(sfxSlider, "SFX", audio.SfxVolume, SetSfxVolume);
    }

    private static void Bind(Slider slider, string title, float initial, System.Action<float> apply)
    {
        var label = slider.GetComponentInChildren<TextMeshProUGUI>(true);
        void Refresh(float value)
        {
            if (label) label.text = $"{title}  <color=#FFDA8B><size=80%>{Mathf.RoundToInt(value * 100)}%</size></color>";
        }

        slider.SetValueWithoutNotify(initial);
        Refresh(initial);
        slider.onValueChanged.AddListener(value =>
        {
            apply(value);
            Refresh(value);
        });
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !DeckTracker.CloseIfOpen() && !DungeonJournal.CloseIfOpen() && !BuffHUD.CloseIfOpen())
            TogglePauseMenu();
    }

    public void SetVolume(float volume) => AudioManager.instance.SetMasterVolume(volume);

    private void SetSfxVolume(float value)
    {
        AudioManager.instance.SetSfxVolume(value);
        if (value > 0 && Time.unscaledTime >= nextPreview)
        {
            nextPreview = Time.unscaledTime + 0.15f;
            SfxManager.Play(Sfx.Chip);
        }
    }

    public void TogglePauseMenu()
    {
        if (isPaused)
        {
            Close();
            return;
        }

        // Chặn click xuyên xuống bàn cược khi Time.timeScale bằng 0.
        if (!backdrop)
        {
            backdrop = new GameObject("SettingsBackdrop", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)backdrop.transform;
            rect.SetParent(settingsPanel.transform.parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        }
        backdrop.transform.SetAsLastSibling();
        settingsPanel.transform.SetAsLastSibling();
        backdrop.SetActive(true);
        settingsPanel.SetActive(true);
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        isPaused = true;
        SfxManager.Play(Sfx.Click);
    }

    private void Close()
    {
        if (!isPaused) return;
        isPaused = false;
        PlayerPrefs.Save();
        settingsPanel.SetActive(false);
        backdrop.SetActive(false);
        Time.timeScale = previousTimeScale;
        if (AudioManager.instance) AudioManager.instance.SaveSettings();
        SfxManager.Play(Sfx.Click);
    }

    public void ReturnToMainMenu()
    {
        Close();
        if (SceneManager.GetActiveScene().name != mainMenuSceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}
