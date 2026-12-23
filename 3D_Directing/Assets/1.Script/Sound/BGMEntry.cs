using System;
using UnityEngine;

/// <summary>SoundLibrary에 등록하는 배경음악 한 곡 설정</summary>
[Serializable]
public class BGMEntry
{
    [SerializeField] private BGMType type;
    [SerializeField] private AudioClip clip;

    // 곡마다 다른 녹음 크기를 맞추는 값. 사용자 볼륨은 믹서에서 따로 적용함
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    public BGMType Type => type;

    public AudioClip Clip => clip;

    public float Volume => volume;
}
