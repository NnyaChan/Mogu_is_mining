using System;
using UnityEngine;
using UnityEngine.UI;

//랜턴 = 하루의 시간. 동굴로 광산에 들어가 있을 때(ZoneDetector.InMine)만 줄어들고, 0이 되면 일차가 종료된다.
//1일차 튜토리얼(TutorialManager.IsActive)이 진행되는 동안에는 줄어들지 않는다.
//랜턴 칸 UI도 함께 관리한다. 칸 하나 프리팹을 칸 수만큼 복제해서 만들고, 남은 칸 수만큼만 보이게 한다.
public class LanternManager : MonoBehaviour
{
    [Header("랜턴")]
    [SerializeField] ZoneDetector zone;        //비워두면 씬에서 자동으로 찾는다
    [SerializeField] float dayDuration = 100f; //하루 시간(초)
    [SerializeField] int segments = 10;        //랜턴 칸 수 (하루 시간을 칸 수로 나눈 만큼이 한 칸)

    [Header("UI")]
    [SerializeField] Image segmentPrefab; //칸 하나 이미지 (프리팹)
    [SerializeField] Transform container; //Horizontal Layout Group이 붙은 부모

    public float Remaining { get; private set; }
    public float SegmentDuration => dayDuration / segments;
    public int SegmentsLeft => Mathf.CeilToInt(Remaining / SegmentDuration);
    public bool Frozen { get; set; } //디버그용: true면 광산 안에서도 닳지 않는다 (DebugMode에서 조정)
    public event Action<int> OnSegmentsChanged; //남은 칸 수가 바뀔 때 (인자: 남은 칸 수)

    TutorialManager tutorial;
    int lastSegments;
    bool emptied;
    Image[] cells; //생성된 칸 UI

    void Awake()
    {
        if (zone == null) zone = FindAnyObjectByType<ZoneDetector>();
        tutorial = FindAnyObjectByType<TutorialManager>(); //없으면 튜토리얼 정지 없이 평소대로 닳는다
        Remaining = dayDuration;
        lastSegments = segments;
        Debug.Log($"[랜턴] {segments}칸 / {dayDuration}초");
    }

    void Start()
    {
        BuildCells();
        RefreshCells(SegmentsLeft);
    }

    void Update()
    {
        if (emptied) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
        if (!zone.InMine) return; //광산 밖에서는 닳지 않음
        if (Frozen) return;
        if (tutorial != null && tutorial.IsActive) return; //튜토리얼 중에는 닳지 않음

        Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);
        RefreshSegments();

        if (Remaining <= 0f)
        {
            emptied = true;
            if (GameManager.Instance != null) GameManager.Instance.EndDay(zone.Zone, true);
            else Debug.LogWarning("[랜턴] GameManager가 씬에 없어 일차 종료를 처리하지 못했습니다.");
        }
    }

    //디버그용: 남은 시간을 직접 설정한다 (0 ~ 하루 시간). 0으로 두면 다음 프레임(광산 안일 때) 일차가 종료된다.
    public void DebugSetRemaining(float seconds)
    {
        if (emptied) return;
        Remaining = Mathf.Clamp(seconds, 0f, dayDuration);
        RefreshSegments();
    }

    //랜턴을 칸 수만큼 회복한다 (일회용 보조배터리). 최대치(하루 시간)를 넘지 않는다.
    //이미 가득 찼거나, 이미 꺼져 일차 종료가 시작됐으면 회복하지 않고 false.
    public bool RestoreSegments(int count)
    {
        if (emptied || count <= 0 || Remaining >= dayDuration) return false;

        float before = Remaining;
        Remaining = Mathf.Min(dayDuration, Remaining + count * SegmentDuration);
        Debug.Log($"[랜턴] {count}칸 회복: {before:F1}초 → {Remaining:F1}초");
        RefreshSegments(); //남은 칸 수가 달라졌으면 칸 UI도 갱신
        return true;
    }

    //남은 칸 수가 바뀌었으면 UI를 갱신한다.
    void RefreshSegments()
    {
        int now = SegmentsLeft;
        if (now != lastSegments)
        {
            lastSegments = now;
            Debug.Log($"[랜턴] 남은 칸: {now}/{segments} (남은 시간 {Remaining:F0}초, 깊이 {zone.Depth})");
            RefreshCells(now);
            OnSegmentsChanged?.Invoke(now);
        }
    }

    //칸 프리팹을 칸 수만큼 복제한다.
    void BuildCells()
    {
        if (segmentPrefab == null || container == null)
        {
            Debug.LogWarning("[랜턴] segmentPrefab 또는 container가 연결되지 않아 랜턴 UI를 만들지 않습니다.");
            return;
        }

        cells = new Image[segments];
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = Instantiate(segmentPrefab, container);
        }
    }

    //남은 칸 수만큼 왼쪽부터 보이게 한다. (오른쪽 칸부터 사라짐)
    void RefreshCells(int left)
    {
        if (cells == null) return;
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].enabled = i < left;
        }
    }
}
