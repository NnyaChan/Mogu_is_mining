using System;
using UnityEngine;
using UnityEngine.Tilemaps;

//채굴 진행도 관리: 채굴 버튼을 누르고 있는 동안 시간이 쌓이고, 다 차면 블록이 파괴된다.
//조준과 입력(어느 칸을 노리는가, 버튼을 누르고 있는가)은 TileBreaker가, 시간 계산은 BlockCatalog가 담당한다.
public class MiningController : MonoBehaviour
{
    [SerializeField] BlockCatalog catalog;
    [SerializeField] bool holdToContinue = true;     //true: 누른 채로 다음 블록으로 넘어가면 계속 채굴
    [SerializeField] int maxRange = 1;               //채굴 가능 거리(칸). 1 = 상하좌우 대각선 1칸

    //TileBreaker에서 가져오는 참조들 (인스펙터에 따로 넣을 필요 없음)
    TileBreaker breaker;
    RandomMapGenerator generator;
    Tilemap frontTilemap;
    Tilemap backTilemap;
    Transform player;
    Floor floor;
    BuffManager buffs; //에너지 음료 효과 (없으면 배율 1)
    PlayerManager playerManager; //벽타기 시작 점프 중에는 채굴 불가

    bool ClimbJumping => playerManager != null && playerManager.IsClimbJumping;

    float duration;
    float elapsed;
    Vector3Int rejectedCell;
    bool hasRejected;
    bool locked;

    //외부 잠금 (다이너마이트를 던지는 중). 켜면 진행 중인 채굴을 바로 취소하고, 끌 때까지 새 채굴을 시작하지 않는다.
    public bool Locked
    {
        get => locked;
        set
        {
            locked = value;
            if (locked && IsMining) Cancel("다이너마이트 사용");
        }
    }

    public bool IsMining { get; private set; }
    public Vector3Int LockedCell { get; private set; } //채굴 중인 칸. 조준(TileBreaker.TargetCell)이 이 칸에서 벗어나면 채굴이 리셋된다
    public float Progress => (IsMining && duration > 0f) ? Mathf.Clamp01(elapsed / duration) : 0f; //0~1
    //곡괭이 단계는 PlayerData.pickaxeLevel이 기준. 테스트 중 조정은 DebugMode에서 한다. (GameManager가 없으면 Lv1)
    public int ToolLevel => (GameManager.Instance != null) ? GameManager.Instance.Data.pickaxeLevel : 1;
    //지금 도구가 마법봉(마지막 곡괭이 단계)인가. 마법봉은 채굴 애니메이션·파괴 이펙트가 따로 있다
    public bool IsMagicWand => ToolLevel >= BlockCatalog.ToolLevelCount;
    //지금 보내는 OnBlockBroken/OnBlockMined가 곡괭이(마법봉 포함)로 캔 블록인가. 다이너마이트 등 BreakBlock(cell)으로 부순 블록이면 false.
    //이벤트를 받는 쪽에서 읽는다 (이벤트 밖에서는 항상 false)
    public bool BreakingWithTool { get; private set; }

    public event Action<Vector3Int, float> OnMiningStarted; //(칸, 걸리는 시간) 애니메이션용
    public event Action OnMiningCancelled;
    public event Action<Vector3Int> OnBlockBroken;
    public event Action<Vector3Int, BlockType> OnBlockMined; //(칸, 블록 종류) 획득 광물 집계용. 카탈로그에 없는 타일은 발생하지 않음

    void Awake()
    {
        breaker = FindAnyObjectByType<TileBreaker>();
        generator = FindAnyObjectByType<RandomMapGenerator>();
        frontTilemap = breaker.FrontTilemap;
        backTilemap = breaker.BackTilemap;
        player = breaker.Player.transform;
        floor = breaker.Floor;
        buffs = FindAnyObjectByType<BuffManager>();
        playerManager = FindAnyObjectByType<PlayerManager>();
    }

    void Update()
    {
        bool pressed = breaker.IsMinePressed; //입력은 TileBreaker가 PlayerInput(Player/Mine)으로 받는다
        bool playing = GameManager.Instance == null || GameManager.Instance.IsPlaying;

        // ── 채굴 중: 진행 또는 취소 판정 ──
        if (IsMining)
        {
            if (!playing) { Cancel("일차 종료 또는 일시정지"); return; }
            if (locked) { Cancel("다이너마이트 사용"); return; }
            if (ClimbJumping) { Cancel("벽타기 점프"); return; }
            if (!pressed) { Cancel("채굴 버튼을 뗌"); return; }
            if (!InRange(LockedCell)) { Cancel("채굴 범위를 벗어남"); return; }
            if (frontTilemap.GetTile(LockedCell) == null) { Cancel("대상 블록이 사라짐"); return; }

            if (breaker.TargetCell != LockedCell)
            {
                //조준 칸이 바뀌면(마우스 이동/플레이어 이동) 진행도를 리셋하고, 아래에서 새 칸으로 다시 시작한다.
                Cancel("조준 칸이 바뀜");
            }
            else if (!breaker.TargetReachable)
            {
                //만약의 경우 대비: 채굴 도중 손이 닿지 않는 상태가 되면 취소
                Cancel("대상 블록에 손이 닿지 않음");
                return;
            }
            else
            {
                elapsed += Time.deltaTime;
                if (elapsed >= duration) Complete();
                return;
            }
        }

        // ── 채굴 중이 아님: 시작 조건 확인 ──
        if (!pressed) { hasRejected = false; return; }
        if (!playing || locked || ClimbJumping) return;

        bool startInput = holdToContinue || breaker.MinePressedThisFrame;
        if (startInput) TryBegin(breaker.TargetCell);
    }

    void TryBegin(Vector3Int cell)
    {
        if (hasRejected && cell == rejectedCell) return; //같은 칸의 거절 로그가 매 프레임 찍히는 것을 방지
        hasRejected = false; //다른 칸을 노리면 거절 기록을 지운다 (돌아왔을 때 다시 판정하도록)

        TileBase tile = frontTilemap.GetTile(cell);
        if (tile == null) return; //빈 칸은 조용히 무시

        if (!InRange(cell)) { Reject(cell, "채굴 범위 밖"); return; }
        if (!breaker.TargetReachable) { Reject(cell, "대각선이 양옆 블록에 막혀 손이 닿지 않음"); return; }

        if (!catalog.TryGetBlockType(tile, out BlockType type))
        {
            Reject(cell, $"BlockCatalog에 등록되지 않은 타일: {tile.name}");
            return;
        }

        int floorIndex = floor.GetFloorIndex(generator.TopCellY - cell.y);
        float time = catalog.GetMiningTime(ToolLevel, type, floorIndex);

        if (time < 0f)
        {
            Reject(cell, $"채굴 불가: {type} / {floorIndex + 1}층 / 곡괭이 Lv{ToolLevel}");
            return;
        }

        //에너지 음료 효과 중이면 채굴 시간 ÷ 배율. 시작할 때 정하므로 캐는 도중 효과가 끝나도 이 블록은 그대로 (애니메이션 속도도 이 시간에 맞춰짐)
        float speedUp = buffs != null ? buffs.MiningSpeedMultiplier : 1f;
        if (time > 0f && speedUp > 0f) time /= speedUp;

        LockedCell = cell;

        if (time == 0f) //즉시 채굴
        {
            Debug.Log($"[채굴 즉시] {type} ({cell.x}, {cell.y}) Lv{ToolLevel}");
            BreakBlock(cell, floorIndex, true);
            return;
        }

        IsMining = true;
        duration = time;
        elapsed = 0f;
        string buffNote = speedUp != 1f ? $" / 채굴 속도 ×{speedUp:0.##}" : "";
        Debug.Log($"[채굴 시작] {type} ({cell.x}, {cell.y}) {time:F2}초 / 곡괭이 Lv{ToolLevel}{buffNote}");
        OnMiningStarted?.Invoke(cell, time);
    }

    void Complete()
    {
        IsMining = false;
        int floorIndex = floor.GetFloorIndex(generator.TopCellY - LockedCell.y);
        Debug.Log($"[채굴 완료] ({LockedCell.x}, {LockedCell.y})");
        BreakBlock(LockedCell, floorIndex, true);
    }

    void Cancel(string reason)
    {
        IsMining = false;
        elapsed = 0f;
        Debug.Log($"[채굴 취소] {reason}");
        OnMiningCancelled?.Invoke();
    }

    void Reject(Vector3Int cell, string reason)
    {
        rejectedCell = cell;
        hasRejected = true;
        Debug.Log($"[채굴 거절] {reason}");
    }

    //외부에서 블록 하나를 바로 부순다 (다이너마이트). 종류·곡괭이 단계와 상관없이 부서지고,
    //곡괭이로 캔 것과 똑같이 뒷배경 타일(그 칸의 층 기준)·파괴/획득 이벤트를 처리한다. 빈 칸이면 아무것도 안 하고 false.
    public bool BreakBlock(Vector3Int cell)
    {
        if (frontTilemap.GetTile(cell) == null) return false;
        BreakBlock(cell, floor.GetFloorIndex(generator.TopCellY - cell.y), false);
        return true;
    }

    //실제 파괴 처리: 앞 타일을 지우고 그 층의 뒷배경 타일을 깐 뒤, 파괴/획득 이벤트를 보낸다.
    //byTool: 곡괭이(마법봉 포함)로 캔 블록이면 true. 이벤트를 보내는 동안 BreakingWithTool로 알려준다.
    void BreakBlock(Vector3Int cell, int floorIndex, bool byTool)
    {
        bool known = catalog.TryGetBlockType(frontTilemap.GetTile(cell), out BlockType type); //타일을 지우기 전에 종류를 확인
        backTilemap.SetTile(cell, floor.floorData[floorIndex].backTile);
        frontTilemap.SetTile(cell, null);
        BreakingWithTool = byTool;
        try
        {
            OnBlockBroken?.Invoke(cell);
            if (known) OnBlockMined?.Invoke(cell, type);
        }
        finally
        {
            BreakingWithTool = false;
        }
    }

    //지금 조준 중인 칸(TileBreaker.TargetCell)을 캘 수 있는가. 포인터 색 표시용 (로그 없음)
    //TryBegin의 거절 조건과 같은 기준: 빈 칸 / 범위 밖 / 막힌 대각선 / 카탈로그 미등록 / 곡괭이 단계 부족이면 false
    public bool CanMineTarget()
    {
        Vector3Int cell = breaker.TargetCell;
        TileBase tile = frontTilemap.GetTile(cell);
        if (tile == null || !InRange(cell) || !breaker.TargetReachable) return false;
        if (!catalog.TryGetBlockType(tile, out BlockType type)) return false;
        int floorIndex = floor.GetFloorIndex(generator.TopCellY - cell.y);
        return catalog.GetMiningTime(ToolLevel, type, floorIndex) >= 0f;
    }

    bool InRange(Vector3Int cell)
    {
        Vector3Int p = frontTilemap.WorldToCell(player.position);
        return Mathf.Abs(cell.x - p.x) <= maxRange && Mathf.Abs(cell.y - p.y) <= maxRange;
    }
}