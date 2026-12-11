using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

//조준 + 채굴 입력 담당: Aim/Mine 액션을 받아 타겟 셀을 정하고 포인터를 표시한다.
//실제 채굴(시간, 취소, 파괴)은 MiningController가 IsMinePressed/TargetCell을 읽어 처리한다.
public class TileBreaker : MonoBehaviour
{
    [SerializeField] private GameObject player; //플레이어를 담을 변수
    [SerializeField] private Tilemap frontTilemap; //광물 타일맵
    [SerializeField] private Tilemap backTilemap; //뒷배경 타일맵
    [SerializeField] private Image pointer;
    [SerializeField] private Floor floor; //플로어 데이터 가져오기
    Vector2 mouseTrans; //마우스의 좌표 (스크린 좌표)
    Vector3 worldMouseTrans; //월드좌표로 변환한 마우스좌표
    Vector3 direction; // 방향벡터를 담을 변수
    Vector3Int targetCell; //목표로 하는 셀
    float angle; //방향계산을 위한 각도를 담을 변수
    int directionIndex; //현 방향벡터가 가르키는 Directions의 인덱스

    bool minePressed;          //Mine 액션을 누르고 있는가
    int minePressedFrame = -1; //Mine 액션을 누른 프레임 (누른 순간 판정용)

    ZoneDetector zone; //광산 입장 상태 확인용 (포인터 표시 조건)
    MiningController miner; //포인터 색 판정용 (캘 수 있는 블록인가)
    InventoryUI inventoryUI; //인벤토리(칸·토글·펼친 패널) 위에서 누른 클릭은 채굴로 보지 않는다
    TutorialManager tutorial; //튜토리얼 클릭 안내(아이템·랜턴·침대) 중에는 채굴하지 않는다 (없어도 됨)

    //다른 스크립트가 읽는 참조 (읽기 전용)
    public GameObject Player => player;
    public Tilemap FrontTilemap => frontTilemap;
    public Tilemap BackTilemap => backTilemap;
    public Floor Floor => floor;

    public Vector3Int TargetCell => targetCell; //MiningController가 읽는 타겟 셀
    public int DirectionIndex => directionIndex; //0=위, 시계방향. 홀수 = 대각선
    public bool TargetReachable { get; private set; } //타겟 셀에 손이 닿는가 (대각선이 양옆 블록에 막히면 false)
    public bool IsMinePressed => minePressed; //채굴 버튼을 누르고 있는가
    public bool MinePressedThisFrame => minePressed && minePressedFrame == Time.frameCount; //이번 프레임에 막 눌렀는가

    //8방향(0=위, 시계방향)에 대응하는 셀 오프셋
    static readonly Vector3Int[] Directions =
    {
        new Vector3Int(0, 1, 0),
        new Vector3Int(1, 1, 0),
        new Vector3Int(1, 0, 0),
        new Vector3Int(1, -1, 0),
        new Vector3Int(0, -1, 0),
        new Vector3Int(-1, -1, 0),
        new Vector3Int(-1, 0, 0),
        new Vector3Int(-1, 1, 0),
    };

    void Awake()
    {
        zone = FindAnyObjectByType<ZoneDetector>();
        miner = FindAnyObjectByType<MiningController>();
        inventoryUI = FindAnyObjectByType<InventoryUI>();
        tutorial = FindAnyObjectByType<TutorialManager>();
    }

    bool TutorialBlocksMining => tutorial != null && tutorial.BlocksMining;

    void Update()
    {
        //포인터는 광산 안에서만 켠다. 일차 종료 연출(정산/암전) 중에는 포인터를 숨기고 조준 갱신을 멈춘다.
        bool locked = GameManager.Instance != null && !GameManager.Instance.IsPlaying;
        bool showPointer = zone != null && zone.InMine && !locked;
        if (pointer.gameObject.activeSelf != showPointer) pointer.gameObject.SetActive(showPointer);
        if (locked) return;

        //누른 채로 튜토리얼 클릭 안내 단계에 들어가면 진행 중이던 채굴도 멈춘다 (떼었다 다시 눌러도 안내가 끝날 때까지 채굴 안 함)
        if (minePressed && TutorialBlocksMining) minePressed = false;

        worldMouseTrans = Camera.main.ScreenToWorldPoint(mouseTrans); //월드좌표로 좌표변경
        direction = worldMouseTrans - player.transform.position; //방향벡터 계산
        angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg; //각도 계산
        if (angle < 0) { angle += 360f; } //-180~180이 아닌 360도 기준으로 변경
        directionIndex = Mathf.RoundToInt(angle / 45f) % 8; // 0이 위쪽방향, 그로부터 차례대로 시계방향으로.

        Vector3Int playerCell = frontTilemap.WorldToCell(player.transform.position);
        targetCell = playerCell + Directions[directionIndex];
        TargetReachable = IsReachable(playerCell, directionIndex);

        //현 시점에서는 단순히 타일의 유무로 표기되어있으나 추후 필요에 따라 태그로 변경이 필요.
        pointer.rectTransform.position = Camera.main.WorldToScreenPoint(frontTilemap.GetCellCenterWorld(targetCell));
        //파란색: 캘 수 있는 블록 / 빨간색: 빈 칸, 막힌 대각선, 곡괭이 단계 부족 등 채굴 불가
        //판정은 MiningController.CanMineTarget()에 맡긴다 (채굴 시작 조건과 같은 기준)
        bool canTarget = (miner != null)
            ? miner.CanMineTarget()
            : frontTilemap.GetTile(targetCell) != null && TargetReachable;
        pointer.color = canTarget ? new Color(0, 0, 1f, 1f) : new Color(1f, 0, 0, 1f);
    }

    //상하좌우(짝수 인덱스)는 항상 닿는다.
    //대각선(홀수 인덱스)은 바로 앞/뒤 인덱스의 직선 칸(예: 오른쪽 위 → 위, 오른쪽) 중 하나라도 비어 있어야 닿는다.
    //둘 다 막혀 있으면 대각선 블록의 뒤쪽이 뚫려 있어도 플레이어 쪽에서 손이 들어갈 틈이 없으므로 채굴 불가.
    bool IsReachable(Vector3Int playerCell, int index)
    {
        if (index % 2 == 0) return true;
        Vector3Int prev = playerCell + Directions[(index + 7) % 8];
        Vector3Int next = playerCell + Directions[(index + 1) % 8];
        return frontTilemap.GetTile(prev) == null || frontTilemap.GetTile(next) == null;
    }

    //PlayerInput 이벤트: Player/Aim (마우스 스크린 좌표)
    //게임패드 조준을 추가할 때는 스틱 방향을 받는 별도 처리가 필요하다.
    public void Aim(InputAction.CallbackContext context)
    {
        mouseTrans = context.ReadValue<Vector2>();
    }

    //PlayerInput 이벤트: Player/Mine (버튼)
    //버튼 액션은 누르기 전부터 눌려 있던 입력에 started를 보내지 않으므로,
    //씬 로드 직후 눌려 있던 클릭은 한 번 떼었다 누를 때까지 채굴로 이어지지 않는다.
    public void Mine(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            //인벤토리(칸·토글·펼친 패널)를 누른 클릭이면 뒤의 블록을 캐지 않는다 (뗄 때까지 채굴 안 함)
            if (inventoryUI != null && inventoryUI.IsPointerOver) return;
            //일시정지 중(설정 창)에 누른 클릭은 버튼용이다. 계속하기를 누르고 바로 뒤의 블록을 캐지 않도록, 떼었다 다시 누를 때까지 무시한다
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
            //튜토리얼 클릭 안내 중(과 안내를 넘긴 그 클릭)에는 블록을 캐지 않는다
            if (TutorialBlocksMining) return;
            minePressed = true;
            minePressedFrame = Time.frameCount;
        }
        else if (context.canceled)
        {
            minePressed = false;
        }
    }

    //액션맵이 꺼지거나 오브젝트가 비활성화되면 canceled가 오지 않을 수 있어 눌림 상태를 풀어둔다.
    void OnDisable()
    {
        minePressed = false;
    }
}
