using UnityEngine;

//침대. 상호작용하면 취침하며 일차를 종료한다. (정산 → 암전 → Day+1 → 자동저장)
//하루가 끝나면 씬이 다시 로드되므로, 새 하루가 시작될 때 플레이어를 기상 위치(wakeUpPoint)로 옮긴다.
//기상 위치는 동굴 이동용 스폰(Spawn_Surface/Spawn_Mine)과 별개다.
public class Bed : Interactable
{
    [SerializeField] Transform wakeUpPoint; //새 하루 시작 시 플레이어가 나타날 위치. 비우면 씬에 배치된 플레이어 위치 그대로 시작

    TutorialManager tutorial;

    //튜토리얼 중 광산에 처음 들어가기 전에는 잘 수 없다 (E키 안내도 뜨지 않는다)
    public override bool CanInteract => tutorial == null || !tutorial.BlocksBed;

    void Awake()
    {
        tutorial = FindAnyObjectByType<TutorialManager>();
    }

    void Start()
    {
        if (wakeUpPoint == null) return;

        PlayerManager player = FindAnyObjectByType<PlayerManager>();
        if (player == null)
        {
            Debug.LogWarning("[상호작용] PlayerManager가 씬에 없어 기상 위치로 옮기지 못했습니다.");
            return;
        }

        player.TeleportTo(wakeUpPoint.position);
        Debug.Log($"[상호작용] 기상 위치 → {wakeUpPoint.name}");
    }

    public override void Interact(PlayerManager player)
    {
        if (GameManager.Instance != null) GameManager.Instance.EndDay(Zone.Surface);
        else Debug.LogWarning("[상호작용] GameManager가 씬에 없어 일차 종료를 처리하지 못했습니다.");
    }
}
