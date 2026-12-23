using System.Collections;
using UnityEngine;

/// <summary>배경음악을 AudioSource 하나로 페이드 교체하며 재생함</summary>
public class BGMPlayer : MonoBehaviour
{
    [Header("===참조===")]
    // Output은 BGM 믹서 그룹으로 연결함
    [SerializeField] private AudioSource source;

    [Header("===런타임 상태===")]
    // 재생 중이거나 페이드인 중인 배경음악. 멈추는 중이면 None
    [SerializeField] private BGMType currentType = BGMType.None;

    private SoundLibrary library;

    // 전환 코루틴은 하나만 둠. 새 요청이 오면 멈추고 현재 볼륨부터 다시 시작함
    private Coroutine transitionCoroutine;

    /// <summary>클립 데이터를 받고 AudioSource를 배경음악용으로 설정함. SoundManager가 호출</summary>
    public void Init(SoundLibrary library, UnityEngine.Audio.AudioMixerGroup group)
    {
        this.library = library;
        source = gameObject.AddComponent<AudioSource>();
        source.outputAudioMixerGroup = group;

        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
    }

    /// <summary>현재 곡을 페이드아웃하고 지정한 곡을 페이드인함. 같은 곡이면 무시</summary>
    public void Play(BGMType type)
    {
        // 같은 곡을 다시 요청하면 처음부터 다시 틀지 않음
        if (type == currentType)
        {
            return;
        }

        if (!library.TryGetBGM(type, out BGMEntry entry))
        {
            Debug.LogWarning($"[BGMPlayer] SoundLibrary에 등록되지 않은 BGM입니다: {type}");
            return;
        }

        currentType = type;
        StartTransition(entry);
    }

    /// <summary>현재 배경음악을 페이드아웃한 뒤 멈춤</summary>
    public void Stop()
    {
        if (currentType == BGMType.None)
        {
            return;
        }

        currentType = BGMType.None;
        StartTransition(null);
    }

    private void StartTransition(BGMEntry next)
    {
        // 진행 중인 페이드를 멈춰도 AudioSource가 하나라 이전 곡이 남지 않음
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }

        transitionCoroutine = StartCoroutine(Transition(next));
    }

    // next가 null이면 페이드아웃 후 멈추기만 함
    private IEnumerator Transition(BGMEntry next)
    {
        float fadeTime = library.BGMFadeTime;

        // 1. 페이드아웃: 지금 볼륨에서 0까지 (끊긴 페이드인도 그 볼륨부터 내려감)
        //    일시정지·시간 정지 중에도 진행되도록 unscaledDeltaTime을 씀
        float startVolume = source.volume;
        for (float time = 0f; time < fadeTime && source.isPlaying; time += Time.unscaledDeltaTime)
        {
            source.volume = Mathf.Lerp(startVolume, 0f, time / fadeTime);
            yield return null;
        }

        source.Stop();

        if (next == null)
        {
            transitionCoroutine = null;
            yield break;
        }

        // 2. 클립 교체 후 0에서 곡별 볼륨까지 페이드인
        source.clip = next.Clip;
        source.volume = 0f;
        source.Play();

        for (float time = 0f; time < fadeTime; time += Time.unscaledDeltaTime)
        {
            source.volume = Mathf.Lerp(0f, next.Volume, time / fadeTime);
            yield return null;
        }

        source.volume = next.Volume;
        transitionCoroutine = null;
    }
}
