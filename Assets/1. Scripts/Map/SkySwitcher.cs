using UnityEngine;

//랜턴 남은 칸 수에 따라 하늘을 바꾼다. 평소엔 낮하늘, nightThreshold칸 이하가 되면 밤하늘.
//랜턴이 회복되어 기준보다 많아지면 다시 낮하늘로 돌아온다. 다음 일차는 씬 재로드로 낮하늘부터 시작한다.
public class SkySwitcher : MonoBehaviour
{
    [SerializeField] LanternManager lantern; //비워두면 씬에서 자동으로 찾는다
    [SerializeField] GameObject daySky;      //낮하늘 오브젝트
    [SerializeField] GameObject nightSky;    //밤하늘 오브젝트
    [SerializeField] int nightThreshold = 3; //남은 칸이 이 값 이하면 밤하늘

    bool? isNight; //마지막으로 적용한 상태 (처음엔 없음)

    void Start()
    {
        if (lantern == null) lantern = FindAnyObjectByType<LanternManager>();
        if (lantern == null)
        {
            Debug.LogWarning("[하늘] LanternManager가 씬에 없어 낮하늘로 고정합니다.");
            Apply(false);
            return;
        }

        lantern.OnSegmentsChanged += OnSegmentsChanged;
        OnSegmentsChanged(lantern.SegmentsLeft);
    }

    void OnDestroy()
    {
        if (lantern != null) lantern.OnSegmentsChanged -= OnSegmentsChanged;
    }

    void OnSegmentsChanged(int left)
    {
        Apply(left <= nightThreshold);
    }

    void Apply(bool night)
    {
        if (isNight == night) return;
        isNight = night;

        if (daySky != null) daySky.SetActive(!night);
        if (nightSky != null) nightSky.SetActive(night);
        Debug.Log($"[하늘] {(night ? "밤하늘" : "낮하늘")}");
    }
}
