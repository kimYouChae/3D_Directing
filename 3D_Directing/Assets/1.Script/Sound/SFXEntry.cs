using System;
using UnityEngine;

/// <summary>SoundLibrary에 등록하는 효과음 하나 설정</summary>
[Serializable]
public class SFXEntry
{
    [SerializeField] private SFXType type;
    [SerializeField] private AudioClip clip;

    // 클립마다 다른 녹음 크기를 맞추는 값. 사용자 볼륨은 믹서에서 따로 적용함
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    // 같은 효과음을 다시 재생할 수 있는 최소 간격(초). 0이면 제한 없음
    [SerializeField, Min(0f)] private float minInterval = 0.05f;

    public SFXType Type => type;

    public AudioClip Clip => clip;

    public float Volume => volume;

    /// <summary>같은 효과음 재생 최소 간격(초)</summary>
    public float MinInterval => minInterval;
}
