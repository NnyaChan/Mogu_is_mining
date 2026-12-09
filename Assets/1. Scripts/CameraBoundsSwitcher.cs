using Unity.Cinemachine;
using UnityEngine;

//광산에 들어가거나 나올 때 시네머신 Confiner2D의 경계를 지상용/지하용으로 바꾼다.
//지상에서는 지상만, 광산 안에서는 광산만 카메라에 보이게 하기 위함.
//ZoneDetector.OnInMineChanged(동굴 상호작용 → SetInMine)를 받아서 교체한다.
public class CameraBoundsSwitcher : MonoBehaviour
{
    [SerializeField] CinemachineConfiner2D confiner; //비우면 씬에서 자동으로 찾는다
    [SerializeField] Collider2D surfaceBounds;       //지상 경계
    [SerializeField] Collider2D mineBounds;          //광산 경계

    ZoneDetector zone;

    void Awake()
    {
        if (confiner == null) confiner = FindAnyObjectByType<CinemachineConfiner2D>();
        zone = FindAnyObjectByType<ZoneDetector>();

        if (confiner == null) Debug.LogWarning("[카메라] CinemachineConfiner2D를 찾지 못했습니다.");
        if (zone == null) Debug.LogWarning("[카메라] ZoneDetector를 찾지 못했습니다.");
    }

    void OnEnable()
    {
        if (zone != null) zone.OnInMineChanged += Apply;
    }

    void OnDisable()
    {
        if (zone != null) zone.OnInMineChanged -= Apply;
    }

    void Start()
    {
        //씬 시작 시 현재 상태에 맞는 경계로 맞춘다 (씬을 다시 불러오면 지상에서 시작)
        Apply(zone != null && zone.InMine);
    }

    //inMine이면 광산 경계, 아니면 지상 경계로 바꾼다.
    void Apply(bool inMine)
    {
        if (confiner == null) return;

        Collider2D target = inMine ? mineBounds : surfaceBounds;
        if (target == null)
        {
            Debug.LogWarning($"[카메라] {(inMine ? "광산" : "지상")} 경계가 연결되지 않았습니다.");
            return;
        }

        confiner.BoundingShape2D = target;
        confiner.InvalidateBoundingShapeCache(); //바꾼 모양을 다시 계산하게 한다 (안 하면 이전 경계를 계속 씀)

        //이전 프레임 상태를 버려서 감쇠(Follow 감쇠·Confiner 감쇠·룩어헤드)를 모두 건너뛰고 새 위치로 바로 붙는다.
        //이게 없으면 경계가 바뀐 뒤 카메라가 옛 위치에서 새 경계 안쪽으로 미끄러지며 튄다.
        if (confiner.ComponentOwner != null) confiner.ComponentOwner.PreviousStateIsValid = false;

        Debug.Log($"[카메라] 경계 교체: {target.name}");
    }
}
