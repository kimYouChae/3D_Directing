using UnityEngine;
using UnityEngine.Audio;

// 구성: SoundManager(루트) 아래에 BGMPlayer(AudioSource 포함)와 SFXPlayer를 자식으로 둠
// View와 Composition Root에서 호출함. Controller, Model 안에서는 Instance를 조회하지 않음
/// <summary>배경음악, 효과음 재생과 볼륨 설정의 진입점</summary>
public class SoundManager : Singleton<SoundManager>
{
    [Header("===참조===")]
    // Master, BGM, SFX 그룹의 Volume을 VolumeSettings의 이름으로 Expose 한 믹서
    private AudioMixer mixer;
    private SoundLibrary library;
    private BGMPlayer bgmPlayer;
    private SFXPlayer sfxPlayer;

    [Header("===설정값===")]
    // 저장된 볼륨이 없을 때(첫 실행) 쓸 볼륨
    [SerializeField, Range(0f, 1f)] private float defaultVolume = 0.8f;

    private VolumeSettings volumeSettings;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        new GameObject(nameof(SoundManager)).AddComponent<SoundManager>();
    }

    protected override void OnSingletonAwake()
    {
        // 씬이 바뀌어도 배경음악이 끊기지 않게 유지함. 이 오브젝트는 씬 루트에 둠
        DontDestroyOnLoad(gameObject);

        // 다른 스크립트의 Start에서 바로 재생할 수 있도록 Awake에서 초기화함
        library = Resources.Load<SoundLibrary>("SoundLibrary");
        mixer = Resources.Load<AudioMixer>("GameSoundMixer");
        var music = new GameObject(nameof(BGMPlayer));
        music.transform.SetParent(transform, false);
        bgmPlayer = music.AddComponent<BGMPlayer>();
        var effects = new GameObject(nameof(SFXPlayer));
        effects.transform.SetParent(transform, false);
        sfxPlayer = effects.AddComponent<SFXPlayer>();
        volumeSettings = new VolumeSettings(mixer, defaultVolume);
        bgmPlayer.Init(library, mixer.FindMatchingGroups("Master/BGM")[0]);
        sfxPlayer.Init(library, mixer.FindMatchingGroups("Master/SFX")[0]);
    }

    private void Start()
    {
        // AudioMixer.SetFloat는 Awake에서 부르면 반영되지 않으므로 Start에서 적용함
        volumeSettings.ApplyAll();
    }

    /// <summary>현재 배경음악을 페이드아웃한 뒤 지정한 배경음악을 페이드인함</summary>
    public void PlayBGM(BGMType type)
    {
        bgmPlayer.Play(type);
    }

    /// <summary>현재 배경음악을 페이드아웃한 뒤 멈춤</summary>
    public void StopBGM()
    {
        bgmPlayer.Stop();
    }

    /// <summary>효과음을 재생함</summary>
    public void PlaySFX(SFXType type)
    {
        sfxPlayer.Play(type);
    }

    /// <summary>재생 중인 효과음을 모두 멈춤. 씬 전환 시 호출함</summary>
    public void StopAllSFX()
    {
        sfxPlayer.StopAll();
    }

    /// <summary>현재 볼륨(0~1)을 반환함. 설정 창 슬라이더 초기값에 씀</summary>
    public float GetVolume(VolumeType type)
    {
        return volumeSettings.Get(type);
    }

    /// <summary>볼륨(0~1)을 바꾸고 바로 적용함. 설정 창 슬라이더 값 변경에 연결함</summary>
    public void SetVolume(VolumeType type, float volume)
    {
        volumeSettings.Set(type, volume);
    }

    /// <summary>현재 볼륨을 저장함. 설정 창을 닫을 때 호출함</summary>
    public void SaveVolume()
    {
        volumeSettings.Save();
    }
}
