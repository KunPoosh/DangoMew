using System;
using UnityEngine;

[CreateAssetMenu(fileName = "MusicLibrary", menuName = "DangoMew/Audio/MusicLibrary")]
public class MusicLibrary : ScriptableObject
{
    public MusicEntry[] entries;

    public MusicEntry Find(string key)
    {
        if (entries == null) return null;
        foreach (var e in entries)
            if (e.key == key) return e;
        return null;
    }
}

[Serializable]
public class MusicEntry
{
    public string key;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    public bool loop = true;
}
