using System;
using System.Collections.Generic;
using UnityEngine;

internal enum CoreSound
{
    CardPlace,
    Attack,
    Impact,
    Navigate,
    Confirm,
    Victory,
    Defeat
}

internal sealed class CoreSoundEffects
{
    private readonly AudioSource source;
    private readonly Dictionary<CoreSound, AudioClip> clips = new();

    internal CoreSoundEffects(GameObject owner)
    {
        source = owner.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0.65f;

        foreach (CoreSound sound in Enum.GetValues(typeof(CoreSound)))
        {
            string path = $"CoreSfx/{sound}";
            AudioClip clip = Resources.Load<AudioClip>(path);
            if (clip != null) clips.Add(sound, clip);
            else Debug.LogWarning($"Missing core sound: Resources/{path}", owner);
        }
    }

    internal void Play(CoreSound sound)
    {
        if (source.isActiveAndEnabled && clips.TryGetValue(sound, out AudioClip clip))
        {
            float volume = sound == CoreSound.Navigate ? 0.45f : 1f;
            source.PlayOneShot(clip, volume);
        }
    }
}
