using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>풀의 AudioSource로 효과음을 재생하고 끝나면 반환함</summary>
public class SFXPlayer : MonoBehaviour
{
    [Header("===참조===")]
    // 풀에서 만드는 AudioSource가 출력할 믹서 그룹
    

    private SoundLibrary library;

    // 이 오브젝트 아래에 AudioSource를 만들어 두는 풀
    private ComponentPool<AudioSource> pool;

    // 대여해서 재생 중인 AudioSource
    private readonly List<AudioSource> playingSources = new List<AudioSource>();

    // 타입별 마지막 재생 시각 (최소 재생 간격 검사용)
    private readonly Dictionary<SFXType, float> lastPlayTimes = new Dictionary<SFXType, float>();

    /// <summary>클립 데이터를 받고 AudioSource 풀을 미리 만듦. SoundManager가 호출</summary>
    public void Init(SoundLibrary library, AudioMixerGroup sfxGroup)
    {
        this.library = library;

        AudioSourceFactory factory = new AudioSourceFactory(sfxGroup);
        pool = new ComponentPool<AudioSource>(factory, library.SFXPoolSize, transform);
    }

    /// <summary>효과음을 재생함. 최소 간격 안에 다시 오면 무시</summary>
    public void Play(SFXType type)
    {
        if (!library.TryGetSFX(type, out SFXEntry entry))
        {
            Debug.LogWarning($"[SFXPlayer] SoundLibrary에 등록되지 않은 SFX입니다: {type}");
            return;
        }

        // 같은 프레임에 여러 번 불려 소리가 겹쳐 커지는 것을 막음
        float now = Time.unscaledTime;
        if (lastPlayTimes.TryGetValue(type, out float lastTime) && now - lastTime < entry.MinInterval)
        {
            return;
        }

        lastPlayTimes[type] = now;

        // 활성화 전에 클립과 볼륨을 먼저 설정함. entry는 인자로 넘겨 람다 캡처(호출마다 GC 할당)를 피함
        AudioSource source = pool.Get(entry, (rented, e) =>
        {
            rented.clip = e.Clip;
            rented.volume = e.Volume;
        });

        source.Play();
        playingSources.Add(source);
    }

    /// <summary>재생 중인 효과음을 모두 멈추고 풀에 돌려줌. 씬 전환 시 호출함</summary>
    public void StopAll()
    {
        playingSources.Clear();

        // 반환하면 비활성화되므로 소리도 같이 멈춤
        pool.ReturnAllRented();
    }

    private void Update()
    {
        // 재생이 끝난 AudioSource를 풀에 반환 (뒤에서부터 지워 인덱스 밀림 방지)
        for (int i = playingSources.Count - 1; i >= 0; i--)
        {
            AudioSource source = playingSources[i];
            if (source.isPlaying)
            {
                continue;
            }

            playingSources.RemoveAt(i);
            pool.Return(source);
        }
    }
}
