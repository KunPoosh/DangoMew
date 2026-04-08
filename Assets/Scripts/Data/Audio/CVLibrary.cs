using System;
using UnityEngine;

[CreateAssetMenu(fileName = "CVLibrary", menuName = "DangoMew/Audio/CVLibrary")]
public class CVLibrary : ScriptableObject
{
    public CVEntry[] entries;

    public CVEntry Find(string key)
    {
        if (entries == null) return null;
        foreach (var e in entries)
            if (e.key == key) return e;
        return null;
    }
}

[Serializable]
public class CVEntry
{
    public string key;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
}
