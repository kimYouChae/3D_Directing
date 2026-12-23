using UnityEngine;
using UnityEngine.Audio;

/// <summary>사용자 볼륨(0~1)을 저장, 불러오고 믹서에 dB로 적용함</summary>
public class VolumeSettings
{
    // 오디오 믹서에서 각 그룹의 Volume을 이 이름으로 Expose 해야 함 (이름이 다르면 적용되지 않음)
    private const string MASTER_PARAM = "MasterVolume";
    private const string BGM_PARAM = "BGMVolume";
    private const string SFX_PARAM = "SFXVolume";

    // PlayerPrefs 저장 키
    private const string MASTER_KEY = "Volume_Master";
    private const string BGM_KEY = "Volume_BGM";
    private const string SFX_KEY = "Volume_SFX";

    // 0이 log 계산에서 -무한대가 되지 않게 막는 최소값 (-80dB, 믹서 최저값)
    private const float MIN_LINEAR = 0.0001f;

    private readonly AudioMixer mixer;

    // 현재 볼륨(0~1)
    private float master;
    private float bgm;
    private float sfx;

    /// <summary>저장된 볼륨을 불러옴. 믹서 적용은 ApplyAll에서 함</summary>
    public VolumeSettings(AudioMixer mixer, float defaultVolume)
    {
        this.mixer = mixer;

        master = PlayerPrefs.GetFloat(MASTER_KEY, defaultVolume);
        bgm = PlayerPrefs.GetFloat(BGM_KEY, defaultVolume);
        sfx = PlayerPrefs.GetFloat(SFX_KEY, defaultVolume);
    }

    // Awake에서 AudioMixer.SetFloat를 부르면 반영되지 않아 Start 이후에 호출해야 함
    /// <summary>현재 볼륨을 믹서에 모두 적용함. SoundManager.Start에서 호출</summary>
    public void ApplyAll()
    {
        Set(VolumeType.Master, master);
        Set(VolumeType.BGM, bgm);
        Set(VolumeType.SFX, sfx);
    }

    /// <summary>현재 볼륨(0~1)을 반환함</summary>
    public float Get(VolumeType type)
    {
        switch (type)
        {
            case VolumeType.Master: return master;
            case VolumeType.BGM: return bgm;
            default: return sfx;
        }
    }

    /// <summary>볼륨(0~1)을 바꾸고 믹서에 바로 적용함. 디스크 저장은 Save에서 함</summary>
    public void Set(VolumeType type, float volume)
    {
        volume = Mathf.Clamp01(volume);

        switch (type)
        {
            case VolumeType.Master: master = volume; break;
            case VolumeType.BGM: bgm = volume; break;
            default: sfx = volume; break;
        }

        // 사람이 듣는 크기에 맞게 0~1을 dB로 바꿔 적용
        float db = Mathf.Log10(Mathf.Max(MIN_LINEAR, volume)) * 20f;
        mixer.SetFloat(GetParamName(type), db);
    }

    /// <summary>현재 볼륨을 PlayerPrefs에 저장함. 설정 창을 닫을 때 호출함</summary>
    public void Save()
    {
        PlayerPrefs.SetFloat(MASTER_KEY, master);
        PlayerPrefs.SetFloat(BGM_KEY, bgm);
        PlayerPrefs.SetFloat(SFX_KEY, sfx);

        // 비정상 종료에도 남도록 바로 디스크에 씀
        PlayerPrefs.Save();
    }

    private string GetParamName(VolumeType type)
    {
        switch (type)
        {
            case VolumeType.Master: return MASTER_PARAM;
            case VolumeType.BGM: return BGM_PARAM;
            default: return SFX_PARAM;
        }
    }
}
