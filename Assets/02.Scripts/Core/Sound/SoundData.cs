using System;
using UnityEngine;

/// <summary>
/// 키 하나에 대응하는 소리 설정. SoundLibrarySO에 목록으로 등록한다.
/// </summary>
[Serializable]
public class SoundData
{
    // key 중복 금지!!
    [SerializeField] private string _key;
    // clips 여러개면 재생할때마다 무작위로 하나를 고릅니다
    [SerializeField] private AudioClip[] _clips = Array.Empty<AudioClip>();
    [Range(0f, 1f)]
    [SerializeField] private float _volume = 1f;

    public string Key => _key;
    public float Volume => _volume;

    /// <summary>등록된 클립 중 하나를 무작위로 고른다. 비어 있으면 null.</summary>
    public AudioClip PickClip()
    {
        if (_clips == null || _clips.Length == 0) return null;
        return _clips[UnityEngine.Random.Range(0, _clips.Length)];
    }
}
