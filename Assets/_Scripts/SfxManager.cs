using System.Collections.Generic;
using UnityEngine;

// ID đã serialize trong prefab AudioManager. Thêm hiệu ứng mới ở cuối danh sách.
public enum Sfx
{
    Hover = 0, Click = 1, Chip = 2, Clear = 3, Deal = 4, Draw = 5, Stand = 6,
    Double = 7, Flip = 8, Blackjack = 9, Bust = 10, Push = 11, Strike = 12,
    Hurt = 13, Block = 14, Victory = 15, Buff = 16, Reroll = 17, Buy = 18,
    Item = 19, Deny = 20, Poison = 21, Burn = 22, GameOver = 23, Heartbeat = 24, Elite = 25
}

[System.Serializable]
public sealed class SfxManager
{
    [System.Serializable]
    public sealed class Cue
    {
        public Sfx sound;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float gain = 1f;
        [Range(0f, 0.15f)] public float pitchVariation;
        [System.NonSerialized] internal float nextPlay;
        [System.NonSerialized] internal int lastClip = -1;
    }

    public Cue[] cues = System.Array.Empty<Cue>();
    private readonly Dictionary<Sfx, Cue> lookup = new Dictionary<Sfx, Cue>();
    private readonly System.Random random = new System.Random();
    private readonly AudioSource[] voices = new AudioSource[10];
    private int cursor;
    private int lastActionFrame = -1;
    private bool clickPending;
    private float volume;

    internal void Initialize(GameObject owner, float initialVolume)
    {
        volume = initialVolume;
        foreach (var cue in cues)
        {
            if (cue != null && cue.clips != null && cue.clips.Length > 0)
                lookup[cue.sound] = cue;
        }
        for (int i = 0; i < voices.Length; i++)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = volume;
            voices[i] = source;
        }
    }

    internal void SetVolume(float value)
    {
        volume = value;
        foreach (var source in voices) source.volume = value;
    }

    public static void Play(Sfx sound)
    {
        if (AudioManager.instance) AudioManager.instance.Effects.PlayCue(sound);
    }

    // Chỉ phát click mặc định khi nút chưa có âm thanh hành động riêng.
    internal void RequestClick() => clickPending = true;

    internal void FlushClick()
    {
        if (clickPending && lastActionFrame != Time.frameCount) PlayCue(Sfx.Click);
        clickPending = false;
    }

    internal static void Combo(Sfx sound, int index)
    {
        if (AudioManager.instance) AudioManager.instance.Effects.PlayCue(sound, 1f + Mathf.Clamp(index, 0, 4) * .1f);
    }

    private void PlayCue(Sfx sound, float pitch = 0f)
    {
        if (volume <= 0f || !lookup.TryGetValue(sound, out var cue)) return;
        if (sound != Sfx.Hover) lastActionFrame = Time.frameCount;
        float now = Time.unscaledTime;
        if (now < cue.nextPlay) return;
        cue.nextPlay = now + (sound == Sfx.Hover ? 0.075f : 0.035f);

        int count = cue.clips.Length;
        int index = count > 1 && cue.lastClip >= 0
            ? (cue.lastClip + random.Next(1, count)) % count
            : random.Next(count);
        var clip = cue.clips[index];
        if (!clip) return;
        cue.lastClip = index;

        // Ưu tiên nguồn đang rảnh, chỉ thay nguồn cũ khi tất cả đều bận.
        for (int i = 0; i < voices.Length; i++)
        {
            if (!voices[cursor].isPlaying) break;
            cursor = (cursor + 1) % voices.Length;
        }
        var voice = voices[cursor];
        cursor = (cursor + 1) % voices.Length;
        if (voice.isPlaying) voice.Stop();
        voice.pitch = pitch > 0 ? pitch : 1f + ((float)random.NextDouble() * 2f - 1f) * cue.pitchVariation;
        voice.PlayOneShot(clip, cue.gain);
    }
}
