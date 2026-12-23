using UnityEngine;
using UnityEngine.Audio;

/// <summary>효과음 풀에 넣을 AudioSource를 생성함</summary>
public class AudioSourceFactory : IObjectFactory<AudioSource>
{
    private const string OBJECT_NAME = "SFXSource";

    // 생성한 AudioSource가 출력할 믹서 그룹 (SFX)
    private readonly AudioMixerGroup outputGroup;

    /// <summary>출력할 믹서 그룹을 받아 팩토리를 생성함</summary>
    public AudioSourceFactory(AudioMixerGroup outputGroup)
    {
        this.outputGroup = outputGroup;
    }

    /// <summary>효과음용으로 설정한 AudioSource를 새로 만듦</summary>
    public AudioSource CreateInstance()
    {
        GameObject obj = new GameObject(OBJECT_NAME);
        AudioSource source = obj.AddComponent<AudioSource>();

        // 대여 후 Play를 직접 부르므로 자동 재생·반복은 끔
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = outputGroup;

        return source;
    }
}
