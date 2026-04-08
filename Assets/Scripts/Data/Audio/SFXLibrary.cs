using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SFXLibrary", menuName = "DangoMew/Audio/SFXLibrary")]
public class SFXLibrary : ScriptableObject
{
    public SFXEntry[] entries;

    public SFXEntry Find(string key)
    {
        if (entries == null) return null;
        foreach (var e in entries)
            if (e.key == key) return e;
        return null;
    }
}

[Serializable]
public class SFXEntry
{
    public string key;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("同帧内同一音效最大并发数")]
    public int maxConcurrent = 3;
    [Tooltip("随机Pitch偏移范围 (±)")]
    [Range(0f, 0.2f)] public float pitchVariation = 0.05f;
}
