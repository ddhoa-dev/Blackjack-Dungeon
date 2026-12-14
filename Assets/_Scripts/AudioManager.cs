using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;
    public AudioClip[] playlist;
    [SerializeField] private SfxManager effects = new SfxManager();
    internal SfxManager Effects => effects;

    private const string MasterKey = "Audio.Master";
    private const string MusicKey = "Audio.Music";
    private const string SfxKey = "Audio.Sfx";
    private readonly System.Random random = new System.Random();
    private AudioSource musicSource;
    private int currentTrackIndex = -1;
    private bool dirty;

    public float MasterVolume { get; private set; }
    public float MusicVolume { get; private set; }
    public float SfxVolume { get; private set; }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        musicSource = GetComponent<AudioSource>();
        if (!musicSource) musicSource = gameObject.AddComponent<AudioSource>();
        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 1f));
        MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, musicSource.volume));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 0.8f));
        AudioListener.volume = MasterVolume;
        musicSource.volume = MusicVolume;
        effects.Initialize(gameObject, SfxVolume);
        SceneManager.sceneLoaded += BindButtons;
    }

    private static void BindButtons(Scene scene, LoadSceneMode mode)
    {
        foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (button.gameObject.scene == scene && !button.GetComponent<ButtonSfx>())
                button.gameObject.AddComponent<ButtonSfx>();
        }
    }

    private void Update()
    {
        if (instance == this && !musicSource.isPlaying) PlayRandomMusic();
    }

    private void LateUpdate()
    {
        if (instance == this) effects.FlushClick();
    }

    public void PlayRandomMusic()
    {
        if (playlist == null || playlist.Length == 0) return;
        int count = playlist.Length;
        int next = count > 1 && currentTrackIndex >= 0
            ? (currentTrackIndex + random.Next(1, count)) % count
            : random.Next(count);
        currentTrackIndex = next;
        musicSource.clip = playlist[next];
        musicSource.Play();
    }

    public void SetMasterVolume(float value)
    {
        AudioListener.volume = MasterVolume = Mathf.Clamp01(value);
        Store(MasterKey, MasterVolume);
    }

    // Giữ API chỉnh nhạc của AudioManager.
    public void SetVolume(float value)
    {
        musicSource.volume = MusicVolume = Mathf.Clamp01(value);
        Store(MusicKey, MusicVolume);
    }

    public void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        effects.SetVolume(SfxVolume);
        Store(SfxKey, SfxVolume);
    }

    private void Store(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        dirty = true;
    }

    public void SaveSettings()
    {
        if (!dirty) return;
        PlayerPrefs.Save();
        dirty = false;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveSettings();
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= BindButtons;
        SaveSettings();
        instance = null;
    }
}
