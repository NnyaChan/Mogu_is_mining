using UnityEngine;

//동굴 입구. 상호작용하면 플레이어를 목적지로 이동시킨다.
//지상 동굴과 광산 안 동굴에 하나씩 붙이고, 서로의 도착 지점을 목적지로 연결한다.
public class CaveEntrance : Interactable
{
    [SerializeField] Transform destination; //이동할 위치
    [SerializeField] bool entersMine;       //광산으로 들어가는 동굴이면 체크 (지상 쪽 동굴), 나오는 동굴이면 해제

    public Transform Destination => destination;
    public bool EntersMine => entersMine;

    ZoneDetector zone;

    void Awake()
    {
        zone = FindAnyObjectByType<ZoneDetector>();
    }

    public override void Interact(PlayerManager player)
    {
        if (destination == null)
        {
            Debug.LogWarning($"[상호작용] {name}의 destination이 연결되지 않았습니다.");
            return;
        }

        //조난 구조로 지상에 올라온 날은 랜턴이 꺼져 있어 광산에 다시 들어갈 수 없다 (침대로 가서 자야 한다)
        if (entersMine && GameManager.Instance != null && GameManager.Instance.RescuedToday)
        {
            Debug.Log("[상호작용] 오늘은 구조된 날이라 광산에 들어갈 수 없습니다. 침대로 가서 자야 합니다.");
            return;
        }

        player.TeleportTo(destination.position);
        if (zone != null) zone.SetInMine(entersMine);
        Debug.Log($"[상호작용] {name} → {destination.name}");
    }
}
