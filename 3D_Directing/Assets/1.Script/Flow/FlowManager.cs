using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// 순서, 현재 Day, 어떤 컷신을 언제 틀지, 언제 조작을 풀지
// 그날 틀 타임라인은 TimelineByDay(SO)에서 꺼냄
public class FlowManager : Singleton<FlowManager>
{
    [SerializeField] private FieldManager field;
    [SerializeField] private Transform roomStart;
    [SerializeField] private Transform fieldStart;

    [SerializeField] private Transform trainingDummy;
    private bool inTraining;

    [Header("===Day===")]
    [SerializeField] private DayData[] days;   // 순서 = Day enum (First, Second, Third), 개수 = 마지막 날

    [Tooltip("Room clutter to hide at the end of each day, in day order.")]
    [SerializeField] private GameObject[] roomClutterByDay;

    public void ClearCompletedDayClutter()
    {
        for (int i = 0; i < roomClutterByDay.Length && i <= (int)CurrentDay; i++)
        {
            if (roomClutterByDay[i]) roomClutterByDay[i].SetActive(false);
        }
    }

    private static MikuCharacter Miku => GameManager.Instance.Miku;
    private static TimelineManager Timeline => TimelineManager.Instance;

    public Day CurrentDay { get; private set; }
    public event Action<Day> DayChanged;   // 아직 구독자 없음 (나중에 FieldState 밝기)

    private bool waitingDream;     // 컴퓨터 E를 받는 구간인지
    public bool CanEnterComputer => waitingDream && !dreamRequested && !inTraining;
    private bool dreamRequested;
    private bool waitingReturn;    // 포탈 E를 받는 구간인지
    private bool returnRequested;
    private bool waitingDayEnd;    // 결과 UI 버튼을 받는 구간인지
    private bool dayEndRequested;

    private void Start() => StartCoroutine(Flow());

    private IEnumerator Flow()
    {
        Miku.IsInRoom = true;
        yield return null;   // MikuCharacter.Start(Locomotion 초기화)보다 뒤에 시작

        // Miku.Teleport(roomStart);
        var opening = Timeline.Opening;
        const double roomMusicLead = 0.5;
        bool roomMusicStarted = false;
        yield return Timeline.Play(opening, time =>
        {
            if (roomMusicStarted || time < opening.duration - roomMusicLead) return;
            SoundManager.Instance.PlayBGM(BGMType.Room);
            roomMusicStarted = true;
        });
        if (!roomMusicStarted) SoundManager.Instance.PlayBGM(BGMType.Room);

        for (int i = 0; i < days.Length; i++)
        {
            // 1일차는 시작 시 1회, 이후엔 전날 "앤드"(아침→밤)가 끝난 직후
            CurrentDay = (Day)i;
            DayChanged?.Invoke(CurrentDay);
            DashLog.Log($"DayChanged day={CurrentDay}");

            yield return RunDay(Timeline.GetDay(CurrentDay), days[i]);
        }

        yield return Timeline.Play(Timeline.Ending);
        DashLog.Log("FlowEnd");
    }

    private IEnumerator RunDay(TimelineByDay timelines, DayData data)
    {
        if (timelines == null) yield break;

        // 방: 시작 -> 해제 -> 컴퓨터 앞에서 E

        Miku.ExitCutscene();

        dreamRequested = false;
        waitingDream = true;
        while (!dreamRequested)
        {
            if (Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame
                && trainingDummy && Miku.IsLocomotion)
            {
                inTraining = !inTraining;
                trainingDummy.gameObject.SetActive(inTraining);
                Miku.IsInRoom = !inTraining;
                Miku.Teleport(inTraining ? fieldStart : roomStart);
                SoundManager.Instance.PlayBGM(inTraining ? BGMType.Field : BGMType.Room);
            }
            yield return null;
        }
        waitingDream = false;

        // 마스터에게 상호작용 -> 필드 도착 (사이에 해제 없음)
        Miku.EnterCutscene();
        var overlay = LobbyUIManager.Instance.FieldOverlay;
        overlay.ShowLoading();
        Miku.Teleport(fieldStart);
        Miku.IsInRoom = false;
        yield return new WaitForSecondsRealtime(3f);
        SoundManager.Instance.PlayBGM(BGMType.Field);
        overlay.BeginIntro(CurrentDay);
        yield return Timeline.Play(timelines.Intro, overlay.SetIntroTime);
        overlay.Hide();

        // 전투: 도착 컷신 끝 -> 1웨이브 생성 -> 조작 해제
        field.SpawnWave1(data);
        Miku.ExitCutscene();
        DashLog.Log($"BattleStart day={CurrentDay}");

        // 1웨이브 전멸 -> 2웨이브 바로 생성 (잠그지 않음)
        yield return new WaitUntil(() => field.AliveCount == 0);
        DashLog.Log("WaveClear wave=1");
        field.SpawnWave2(data);

        // 2웨이브 전멸 + 공격·회피·궁극기가 끝나 Locomotion으로 돌아올 때까지
        yield return new WaitUntil(() => field.AliveCount == 0);
        yield return new WaitUntil(() => Miku.IsLocomotion && !field.FinalBlowPlaying);
        DashLog.Log($"DayClear day={CurrentDay}");

        // 포탈에서 E
        field.OpenPortal();
        returnRequested = false;
        waitingReturn = true;
        yield return new WaitUntil(() => returnRequested);
        waitingReturn = false;

        // 결과 UI: 잠그고(클릭이 공격으로 안 들어가게) 커서 풀기 -> 버튼 대기
        Miku.EnterCutscene();
        yield return WaitResult();

        // 방 복귀 -> 앤드
        field.Cleanup();
        Miku.IsInRoom = true;
        Miku.Teleport(roomStart);
        SoundManager.Instance.StopBGM();
        yield return Timeline.PlayAll(timelines.End);
        SoundManager.Instance.PlayBGM(BGMType.Room);
    }

    private IEnumerator WaitResult()
    {
        LobbyUIManager.Instance.ShowResult();

        dayEndRequested = false;
        waitingDayEnd = true;
        yield return new WaitUntil(() => dayEndRequested);
        waitingDayEnd = false;

        LobbyUIManager.Instance.HideResult();
    }

    // LobbyUIManager의 결과 버튼이 부름
    public void RequestDayEnd()
    {
        if (!waitingDayEnd)
        {
            DashLog.Log("DayEndIgnored");
            return;
        }
        dayEndRequested = true;
        DashLog.Log("DayEndRequest");
    }

    // InteractZone이 부름: 타입에 따라 기다리던 구간만 진행 (아니면 무시)
    public void RequestInteract(InteractType type)
    {
        switch (type)
        {
            case InteractType.Computer when CanEnterComputer:
                dreamRequested = true;
                DashLog.Log("Interact dream");
                break;
            case InteractType.Portal when waitingReturn:
                returnRequested = true;
                DashLog.Log("Interact return");
                break;
            default:
                DashLog.Log($"InteractIgnored type={type}");
                break;
        }
    }
}
