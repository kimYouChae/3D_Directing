using System.Collections.Generic;
using UnityEngine;

// 타입과 클립은 이 에셋에서 직접 연결함. 클립 파일 이름으로 찾지 않음
/// <summary>배경음악, 효과음 클립과 재생 설정 데이터</summary>
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Data/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [Header("===BGM===")]
    [SerializeField] private List<BGMEntry> bgmEntries = new List<BGMEntry>();

    // 페이드아웃·페이드인 각각에 걸리는 시간(초)
    [SerializeField, Min(0f)] private float bgmFadeTime = 0.5f;

    [Header("===SFX===")]
    [SerializeField] private List<SFXEntry> sfxEntries = new List<SFXEntry>();

    // 미리 만들어 둘 효과음 AudioSource 수. 동시에 겹쳐 나는 최대 효과음 수에 맞춤
    [SerializeField, Min(0)] private int sfxPoolSize = 8;

    // 타입별 조회용. 리스트는 인스펙터용이고 런타임 조회는 Dictionary로 함
    private Dictionary<BGMType, BGMEntry> bgmByType;
    private Dictionary<SFXType, SFXEntry> sfxByType;

    /// <summary>페이드아웃, 페이드인 각각의 시간(초)</summary>
    public float BGMFadeTime => bgmFadeTime;

    public int SFXPoolSize => sfxPoolSize;

    /// <summary>타입에 해당하는 배경음악 설정을 찾음</summary>
    public bool TryGetBGM(BGMType type, out BGMEntry entry)
    {
        if (bgmByType == null)
        {
            BuildLookup();
        }

        return bgmByType.TryGetValue(type, out entry);
    }

    /// <summary>타입에 해당하는 효과음 설정을 찾음</summary>
    public bool TryGetSFX(SFXType type, out SFXEntry entry)
    {
        if (sfxByType == null)
        {
            BuildLookup();
        }

        return sfxByType.TryGetValue(type, out entry);
    }

    private void BuildLookup()
    {
        // 중복 타입은 OnValidate에서 경고하므로 여기서는 먼저 등록된 항목을 씀
        bgmByType = new Dictionary<BGMType, BGMEntry>();
        foreach (BGMEntry entry in bgmEntries)
        {
            if (entry != null && entry.Type != BGMType.None && entry.Clip != null)
                bgmByType.TryAdd(entry.Type, entry);
        }

        sfxByType = new Dictionary<SFXType, SFXEntry>();
        foreach (SFXEntry entry in sfxEntries)
        {
            if (entry != null && entry.Type != SFXType.None && entry.Clip != null)
                sfxByType.TryAdd(entry.Type, entry);
        }
    }

    private void OnValidate()
    {
        // 인스펙터 값이 바뀌면 조회 캐시를 다시 만듦
        bgmByType = null;
        sfxByType = null;

        // 설정값 검사는 여기서 한 번만 함
        HashSet<BGMType> bgmTypes = new HashSet<BGMType>();
        foreach (BGMEntry entry in bgmEntries)
        {
            if (entry == null) continue;
            if (entry.Type == BGMType.None || entry.Clip == null)
            {
                Debug.LogWarning($"[SoundLibrary] BGM 항목에 타입 또는 클립이 비어 있습니다: {entry.Type}");
            }

            if (!bgmTypes.Add(entry.Type))
            {
                Debug.LogWarning($"[SoundLibrary] BGM 타입이 중복되었습니다: {entry.Type}");
            }
        }

        HashSet<SFXType> sfxTypes = new HashSet<SFXType>();
        foreach (SFXEntry entry in sfxEntries)
        {
            if (entry == null) continue;
            if (entry.Type == SFXType.None || entry.Clip == null)
            {
                Debug.LogWarning($"[SoundLibrary] SFX 항목에 타입 또는 클립이 비어 있습니다: {entry.Type}");
            }

            if (!sfxTypes.Add(entry.Type))
            {
                Debug.LogWarning($"[SoundLibrary] SFX 타입이 중복되었습니다: {entry.Type}");
            }
        }
    }
}
