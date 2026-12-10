using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

//다이너마이트 사용 처리. (MainScene에 하나 둔다. Inventory와 같은 오브젝트에 붙여도 된다)
//사용 → 채굴 취소 + 던지기 애니메이션 재생(그동안 이동 불가) → 애니메이션이 끝나면 폭발.
//폭발: 사용한 순간 플레이어가 서 있던 칸을 중심으로 반경 안의 블록을 종류·곡괭이 단계와 상관없이 모두 부순다 (광물은 곡괭이로 캔 것과 똑같이 획득).
//반경은 ItemCatalog 표(단계 × 놓은 칸의 층). 0이면 이 층에서는 효과가 없다 (아이템은 소모됨).
public class DynamiteThrower : MonoBehaviour
{
    PlayerManager player;
    MiningController mining;
    RandomMapGenerator generator;
    Tilemap frontTilemap;
    Floor floor;

    //던지기 시작 ~ 폭발까지 true. 이 동안에는 다이너마이트를 또 쓸 수 없다.
    public bool IsBusy { get; private set; }

    //폭발할 때 (다이너마이트 단계 1~3). AudioManager가 단계별 크기로 폭발음을 낸다
    public event Action<int> OnExploded;

    void Awake()
    {
        player = FindAnyObjectByType<PlayerManager>();
        mining = FindAnyObjectByType<MiningController>();
        generator = FindAnyObjectByType<RandomMapGenerator>();
        TileBreaker breaker = FindAnyObjectByType<TileBreaker>();
        if (breaker != null)
        {
            frontTilemap = breaker.FrontTilemap;
            floor = breaker.Floor;
        }
    }

    //다이너마이트 사용 요청 (level = 1~3). 던지기를 시작했으면 true (아이템 소모).
    //이미 던지는 중이거나 필요한 참조가 없으면 false (소모하지 않음). 사용 불가 층이어도 던지기는 하므로 true.
    public bool TryThrow(int level)
    {
        if (IsBusy)
        {
            Debug.Log("[다이너마이트] 이미 던지는 중이라 사용할 수 없음");
            return false;
        }
        if (player == null || mining == null || generator == null || frontTilemap == null || floor == null)
        {
            Debug.LogWarning("[다이너마이트] 씬에서 PlayerManager / MiningController / RandomMapGenerator / TileBreaker를 찾지 못해 사용할 수 없습니다.");
            return false;
        }
        if (player.IsClimbJumping)
        {
            Debug.Log("[다이너마이트] 벽타기 점프 중이라 사용할 수 없음");
            return false;
        }
        ItemCatalog catalog = GameManager.Instance != null ? GameManager.Instance.ItemCatalog : null;
        if (catalog == null)
        {
            Debug.LogError("[다이너마이트] ItemCatalog가 없어 사용할 수 없습니다. GameManager에 연결하세요.");
            return false;
        }

        //폭발 중심 = 지금 플레이어가 서 있는 칸. 층(반경)도 이 칸 기준
        Vector3Int center = frontTilemap.WorldToCell(player.transform.position);
        int floorIndex = floor.GetFloorIndex(generator.TopCellY - center.y);
        int radius = catalog.GetDynamiteRadius(level, floorIndex);

        StartCoroutine(ThrowRoutine(level, center, floorIndex, radius));
        return true;
    }

    IEnumerator ThrowRoutine(int level, Vector3Int center, int floorIndex, int radius)
    {
        IsBusy = true;
        mining.Locked = true;               //진행 중인 채굴 취소 + 폭발까지 채굴 불가
        float throwTime = player.BeginThrow(level); //던지기 애니메이션 + 이동 정지
        Debug.Log($"[다이너마이트] Lv{level} 사용: 중심 ({center.x}, {center.y}) {floorIndex + 1}층, 반경 {radius}칸, 폭발까지 {throwTime:F2}초");

        //던지기 애니메이션이 끝나면 폭발 (클립을 못 찾았으면 다음 프레임에 바로)
        if (throwTime > 0f) yield return new WaitForSeconds(throwTime);
        else yield return null;

        //던지는 사이에 랜턴이 꺼져 하루가 끝났으면 터뜨리지 않는다 (정산이 이미 시작됨)
        bool playing = GameManager.Instance == null || GameManager.Instance.IsPlaying;
        if (playing)
        {
            OnExploded?.Invoke(level);
            Explode(center, radius);
        }
        else Debug.Log("[다이너마이트] 하루가 끝나 폭발하지 않음");

        Finish();
    }

    //던지기 정리: 이동·채굴 잠금 해제. 던지는 도중 이 오브젝트가 꺼져 코루틴이 멈춰도
    //플레이어가 묶인 채로 남지 않도록 OnDisable에서도 부른다.
    void Finish()
    {
        if (!IsBusy) return;
        IsBusy = false;
        if (player != null) player.EndThrow();
        if (mining != null) mining.Locked = false;
    }

    void OnDisable()
    {
        Finish();
    }

    //중심 칸에서 거리 ≤ 반경 + 0.5 인 칸을 원 모양으로 부순다 (반경 3 → 지름 7칸). 맵 밖·빈 칸은 건너뛴다.
    void Explode(Vector3Int center, int radius)
    {
        if (radius <= 0)
        {
            Debug.Log("[다이너마이트] 이 층에서는 효과가 없음 (블록이 부서지지 않음)");
            return;
        }

        float limit = (radius + 0.5f) * (radius + 0.5f);
        int broken = 0;
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (dx * dx + dy * dy > limit) continue;

                Vector3Int cell = new Vector3Int(center.x + dx, center.y + dy, center.z);
                if (cell.x < generator.LeftCellX || cell.x > generator.RightCellX) continue;  //맵 가로 범위 밖
                if (cell.y > generator.TopCellY || cell.y < generator.BottomCellY) continue;  //맵 위(지상)·맵 바닥 아래
                if (mining.BreakBlock(cell)) broken++; //빈 칸이면 false
            }
        }
        Debug.Log($"[다이너마이트] 폭발: 블록 {broken}개 파괴");
    }
}
