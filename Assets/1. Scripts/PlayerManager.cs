using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

//플레이어 이동 담당: 좌우 이동, 벽타기(스페이스바), 벽타기 시작 점프, 순간이동, 바닥·벽타기 가능 판정.
//보이는 부분(모델 전환, 좌우 반전, 애니메이션)은 같은 오브젝트의 PlayerAnimation에 맡긴다.
//일차 종료 연출(정산/암전) 중에는 입력을 받지 않는다.
public class PlayerManager : MonoBehaviour
{
    [SerializeField] CapsuleCollider2D collider; //플레이어의 콜라이더
    [SerializeField] Rigidbody2D rigid; //플레이어의 리지드바디
    [SerializeField] private LayerMask groundLayer; //바닥으로 인식할 레이어.
    [SerializeField] int bedrockRows = 2; //맵 최상단 위에 BackTile로 깐 배드락 줄 수. 광산 안처럼 취급한다 (벽타기 시작·해제, 판 칸처럼 이동)
    [SerializeField] int surfaceClimbRows = 1; //배드락 위로 벽타기가 가능한 줄 수 (1 = 지상 한 줄)

    //TileBreaker에서 가져오는 참조 (인스펙터에 따로 넣을 필요 없음)
    Tilemap frontTilemap;
    Tilemap backTilemap;
    RandomMapGenerator generator;

    const float RayGroundDistance = 1f;   //바닥 판정 레이캐스트를 쏠 거리
    const float LookAheadDistance = 0.1f; //레이캐스트를 이동 방향으로 앞당길 거리

    //벽타기를 끝낼 수 없는 남은 시간(초). 0보다 크면 바닥에 닿아도 벽타기가 유지된다.
    //벽타기 시작 시 1초, 방향키 입력이 바뀔 때마다 0.5초로 다시 채워진다.
    float climbTime = 0f;

    private Vector2 inputVec;
    private float speed = 3f;
    bool isClimb = false;

    //벽타기 시작 점프: 클립 길이(자동) 동안 climbJumpHeight만큼 위로 올라간다. 위가 막히면 거기서 멈춘다.
    [Header("벽타기 시작 점프")]
    [SerializeField] float climbJumpHeight = 1f; //올라가는 높이 (월드 단위, 1 = 한 칸). 곡선 값 1일 때의 높이
    [SerializeField] AnimationCurve climbJumpCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f); //시간(0~1) → 높이 비율. 애니메이션 느낌에 맞춰 조절

    PlayerAnimation anim; //같은 오브젝트의 애니메이션 담당 (없으면 이동만 한다)
    BuffManager buffs; //커피 효과 (없으면 배율 1)
    InputAction climbAction; //벽타기 키(스페이스바). 방향키 입력 시점에 눌림 상태를 확인한다

    //벽타기 시작 점프 진행 상태
    float climbJumpDuration; //클립 길이(초)
    float climbJumpElapsed;
    float climbJumpStartY;   //점프 시작 시 리지드바디 y

    void Awake()
    {
        anim = GetComponent<PlayerAnimation>();
        if (anim == null) Debug.LogWarning("[플레이어] 같은 오브젝트에 PlayerAnimation이 없습니다. 애니메이션·모델 전환 없이 이동만 합니다.");
    }

    void Start()
    {
        climbAction = GetComponent<PlayerInput>().actions["Climbing"];
        TileBreaker breaker = FindAnyObjectByType<TileBreaker>();
        frontTilemap = breaker.FrontTilemap;
        backTilemap = breaker.BackTilemap;
        generator = FindAnyObjectByType<RandomMapGenerator>();
        buffs = FindAnyObjectByType<BuffManager>();
    }

    //일차 종료 연출(정산/암전) 중에는 입력을 받지 않고 멈춘다.
    public bool InputLocked => GameManager.Instance != null && !GameManager.Instance.IsPlaying;

    //다이너마이트를 던지는 중 (던지기 시작 ~ 폭발). 이동·벽타기·상호작용 입력을 받지 않는다.
    public bool IsThrowing { get; private set; }

    //벽타기 모드인가 (점프 중 포함). TutorialManager가 벽타기 성공 판정에 쓴다.
    public bool IsClimbing => isClimb;

    //벽타기 시작 점프 중. 던지기처럼 이동·채굴·상호작용·다이너마이트 입력을 받지 않는다.
    public bool IsClimbJumping { get; private set; }

    //효과음용 (AudioManager가 읽음). 지상에서 걷는 중 / 벽타기 중 실제로 움직이는 중
    public bool IsWalking { get; private set; }
    public bool IsClimbMoving { get; private set; }

    //다이너마이트 던지기 애니메이션을 처음부터 재생하고, 끝날 때까지 이동을 멈춘다 (지상 = 앞모습, 벽타기 = 뒷모습).
    //level: 던지는 다이너마이트 단계(1~3, 손에 든 스프라이트용).
    //재생 시간(초)을 반환한다. 상태나 클립을 찾지 못하면 0 (바로 폭발). 끝나면 반드시 EndThrow를 부를 것.
    public float BeginThrow(int level)
    {
        IsThrowing = true;
        return anim != null ? anim.PlayThrow(level) : 0f;
    }

    //이번 던지기에서 던지기 애니메이션의 다이너마이트 이미지가 마지막으로 보였던 위치 (폭발 위치). EndThrow 전에 읽을 것.
    //이미지가 한 번도 보이지 않았으면(PlayerAnimation·이미지·클립 없음) false.
    public bool TryGetThrownDynamitePosition(out Vector3 position)
    {
        if (anim != null && anim.TryGetThrownDynamitePosition(out position)) return true;
        position = transform.position;
        return false;
    }

    //던지기가 끝났을 때(폭발 후) 호출한다. 이동 입력을 다시 받고, 애니메이션을 대기 상태로 되돌린다.
    public void EndThrow()
    {
        if (!IsThrowing) return;
        IsThrowing = false;
        if (anim != null) anim.PlayIdle();
    }

    //벽타기 속도 = 기본 속도 × 클로 배율. 클로 단계는 PlayerData.clawLevel 기준이라 상위 단계가 하위 단계를 대신한다 (중첩 없음).
    //DebugMode로 단계를 바꿔도 바로 반영되도록 매번 읽는다. GameManager나 ItemCatalog가 없으면 배율 1.
    float ClimbSpeed
    {
        get
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Data == null || gm.ItemCatalog == null) return speed;
            return speed * gm.ItemCatalog.GetClawClimbMultiplier(gm.Data.clawLevel);
        }
    }

    void Update()
    {
        if (IsClimbJumping) //점프 이동은 FixedUpdate에서 처리
        {
            IsWalking = false;
            IsClimbMoving = false;
            return;
        }

        if (InputLocked || IsThrowing) //일차 종료 연출 중, 다이너마이트 던지는 중
        {
            //잠긴 동안(조난 구조·설정 창·컷신 등)에는 Move 이벤트를 받지 않으므로, 잠기기 전 방향키 입력을 지운다.
            //지우지 않으면 잠긴 사이 키를 떼도(canceled 무시) 풀린 뒤 누르지 않은 방향으로 계속 움직인다.
            //풀린 뒤에는 방향키를 새로 눌러야 움직인다. (던지는 중에는 입력을 기억해 끝나면 바로 움직이므로 지우지 않는다)
            if (InputLocked) inputVec = Vector2.zero;
            SetVelocity(0f, isClimb ? 0f : rigid.linearVelocity.y); //좌우로 미끄러지지 않게 멈춤 (낙하 중이면 중력은 유지)
            UpdateAnimation(false, Vector2.zero); //이동·채굴 파라미터를 끈다 (던지기 상태는 전환이 없어 영향 없음)
            return;
        }

        bool walking = false;                //지상에서 실제로 걷는 중인지 (애니메이션용)
        Vector2 climbMove = Vector2.zero;     //벽타기 중 실제로 움직이는 축 (애니메이션용, 절댓값)

        //이동은 리지드바디 속도로 처리한다. (transform으로 위치를 직접 옮기면 벽에 파고들었다가 물리에 밀려나며 떨린다)
        //물리 한 스텝이 한 프레임보다 길 수 있으므로, 벽타기 가능 판정은 둘 중 긴 시간만큼 앞을 내다본다.
        //벽타기 중에는 클로 배율이 붙은 속도를 쓴다 (바닥에 닿아 좌우로만 움직이는 경우 포함)
        //커피 효과 중이면 걷기·벽타기 모두 이동 속도 배율을 더 곱한다 (벽타기 = 기본 × 클로 × 커피)
        float moveSpeed = (isClimb ? ClimbSpeed : speed) * (buffs != null ? buffs.MoveSpeedMultiplier : 1f);
        float lookAhead = moveSpeed * Mathf.Max(Time.deltaTime, Time.fixedDeltaTime);
        if (isClimb && CanClimbTo(this.transform.position + (Vector3)(inputVec * lookAhead)))
        {
            SetVelocity(inputVec.x * moveSpeed, inputVec.y * moveSpeed);
            climbMove = new Vector2(Mathf.Abs(inputVec.x), Mathf.Abs(inputVec.y));
            if (climbTime <= 0 && !IsClimbHeld && IsGrounded()) ExitClimb(); //바닥에 닿으면 벽타기 종료 (스페이스바를 누르고 있는 동안은 유지)
        }
        else if (!isClimb || IsGrounded()) //벽타기 중에는 막힌 칸에 공중으로 파고들지 않도록 바닥에서만 좌우 이동
        {
            //일반 상태: 세로 속도는 중력에 맡긴다. 벽타기 중(중력 0)에는 세로로 흘러가지 않게 0
            SetVelocity(inputVec.x * moveSpeed, isClimb ? 0f : rigid.linearVelocity.y);
            walking = inputVec.x != 0;
        }
        else
        {
            SetVelocity(0f, 0f); //벽타기 중 갈 수 없는 방향: 제자리에 멈춤 (중력 0이라 남은 속도로 미끄러지지 않게)
        }

        if (anim != null) anim.UpdateFacing(inputVec.x);
        UpdateAnimation(walking, climbMove);

        if (climbTime > 0) { climbTime -= Time.deltaTime; }
    }

    //벽타기 키(스페이스바)를 누르고 있는지
    bool IsClimbHeld => climbAction != null && climbAction.IsPressed();

    void SetVelocity(float x, float y)
    {
        rigid.linearVelocity = new Vector2(x, y);
    }

    //PlayerInput 이벤트: Player/Move
    public void Move(InputAction.CallbackContext context)
    {
        if (InputLocked) return;
        inputVec = context.ReadValue<Vector2>();
        climbTime = 0.5f;
        if (IsThrowing || IsClimbJumping) return; //던지는 중·점프 중에는 입력만 기억하고 방향 전환·벽타기 시작은 하지 않는다 (끝나면 기억한 입력으로 바로 움직임)
        if (anim != null) anim.UpdateFacing(inputVec.x);
    }

    //효과음 상태를 정하고, 이동 결과를 애니메이션에 넘긴다.
    void UpdateAnimation(bool walking, Vector2 climbMove)
    {
        //효과음 상태 (벽타기 중 바닥에서 좌우로 움직여도 벽타기 소리)
        IsWalking = !isClimb && walking;
        IsClimbMoving = isClimb && (walking || climbMove != Vector2.zero);

        if (anim != null) anim.SetMoveParams(walking, climbMove);
    }

    //PlayerInput 이벤트: Player/Climbing
    //발이 땅에 닿아 있을 때 스페이스바를 누르면 방향키 없이 바로 벽타기를 시작한다. 시작하면 위로 뛰어오르는 점프를 먼저 한다.
    //벽타기 중(점프 끝난 뒤)에 다시 누르면 벽타기를 해제한다.
    //Value 타입 액션이라 한 번 누를 때 started·performed가 둘 다 오므로, performed에서만 처리한다 (뗄 때 canceled도 무시)
    public void ClimbCheck(InputAction.CallbackContext context)
    {
        if (!context.performed || context.ReadValue<float>() <= 0f) return;
        if (InputLocked || IsThrowing || IsClimbJumping) return;
        if (backTilemap.WorldToCell(this.transform.position).y > ClimbAreaTopCellY) return; //지상(맵 최상단 + 배드락 위)에서는 벽타기를 시작할 수 없다
        if (!isClimb)
        {
            if (!IsGrounded()) return; //벽타기는 발이 땅에 닿아 있을 때만 시작할 수 있다 (떨어지는 중에는 불가)
            climbTime = 1f; //벽타기 시작 후 1초 동안은 바닥에 닿아도 벽타기가 끝나지 않는다 (점프가 있으면 점프가 끝난 뒤 다시 채운다)
            isClimb = true;
            if (anim != null) anim.SetClimbModel(true);
            rigid.gravityScale = 0;
            rigid.linearVelocity = Vector2.zero; //남은 속도로 흘러가지 않게
            Debug.Log("[플레이어] 벽타기 시작");
            BeginClimbJump();
        }
        else
        {
            ExitClimb(); //벽타기 중 다시 누르면 (공중이어도) 벽타기 해제 → 중력으로 떨어진다
        }
    }

    //벽타기 시작 점프: 제자리 점프 애니메이션을 재생하고, 클립 길이 동안 위로 올린다.
    //상태나 클립을 찾지 못하면 점프 없이 바로 벽타기.
    void BeginClimbJump()
    {
        float length = anim != null ? anim.PlayClimbJump() : 0f;
        if (length <= 0f) return;

        IsClimbJumping = true;
        climbJumpDuration = length;
        climbJumpElapsed = 0f;
        climbJumpStartY = rigid.position.y;
        Debug.Log($"[플레이어] 벽타기 점프 시작 ({length:F2}초, 높이 {climbJumpHeight})");
    }

    void FixedUpdate()
    {
        if (IsClimbJumping) UpdateClimbJump();
    }

    //점프 진행 (물리 스텝마다): 곡선에 따른 목표 높이까지 세로 속도로 올린다. 위 칸이 막혀 갈 수 없으면 그 자리에 멈춘다 (애니메이션은 끝까지 재생).
    //속도 = 남은 거리 ÷ 물리 스텝 시간이라 다음 스텝에 정확히 목표 높이에 닿는다.
    //(Update에서 프레임 시간으로 나누면 물리 스텝이 프레임보다 길 때 목표를 몇 배씩 지나쳐 위아래로 튀며 발산한다)
    void UpdateClimbJump()
    {
        //지난 스텝에서 끝 높이로 가는 속도를 줬으면, 이번 스텝에 끝낸다 (마지막 이동이 0으로 지워지지 않게)
        if (climbJumpElapsed >= climbJumpDuration)
        {
            EndClimbJump();
            return;
        }

        float step = Time.fixedDeltaTime;
        climbJumpElapsed += step;
        float t = Mathf.Clamp01(climbJumpElapsed / climbJumpDuration);
        float targetY = climbJumpStartY + climbJumpHeight * climbJumpCurve.Evaluate(t);
        float dy = targetY - rigid.position.y;

        float vy = 0f;
        if (Mathf.Abs(dy) > 0.0001f && CanClimbTo(rigid.position + new Vector2(0f, dy)))
        {
            vy = dy / step;
        }
        SetVelocity(0f, vy);
    }

    //점프 끝: 벽타기 상태로 이어간다 (대기 애니메이션, 바닥 판정 유예 다시 채움).
    void EndClimbJump()
    {
        if (!IsClimbJumping) return;
        IsClimbJumping = false;
        SetVelocity(0f, 0f);
        climbTime = 1f;
        if (anim != null) anim.PlayIdle();
        Debug.Log("[플레이어] 벽타기 점프 끝");
    }

    //벽타기를 끝내고 일반 상태(앞모습, 중력 1)로 되돌린다.
    void ExitClimb()
    {
        if (!isClimb) return;
        IsClimbJumping = false; //점프 도중 순간이동(구조 등)으로 끝나는 경우
        isClimb = false;
        if (anim != null) anim.SetClimbModel(false);
        rigid.gravityScale = 1;
        Debug.Log("[플레이어] 벽타기 종료");
    }

    //해당 위치(월드 좌표)로 순간이동한다. 벽타기 중이었다면 일반 상태로 되돌린다.
    public void TeleportTo(Vector3 position)
    {
        ExitClimb();
        climbTime = 0f;
        rigid.linearVelocity = Vector2.zero;

        position.z = this.transform.position.z;
        Vector3 delta = position - this.transform.position;
        this.transform.position = position;
        rigid.position = position; //Interpolate가 켜져 있으면 transform만 바꾸면 이전 위치로 되돌아갈 수 있어 리지드바디도 함께 옮긴다
        CinemachineCore.OnTargetObjectWarped(this.transform, delta); //카메라가 감쇠로 끌려가지 않고 바로 따라오게 한다
    }

    //벽타기 구역의 맨 위 줄: 맵 최상단 + 그 위 배드락 줄. 이보다 위는 지상
    int ClimbAreaTopCellY => generator.TopCellY + bedrockRows;

    //벽타기 중 해당 위치(월드 좌표)로 이동할 수 있는지 판정한다.
    bool CanClimbTo(Vector3 worldPos)
    {
        Vector3Int cell = backTilemap.WorldToCell(worldPos);

        if (cell.x < generator.LeftCellX || cell.x > generator.RightCellX) return false; //맵 가로 범위 밖
        if (cell.y < generator.BottomCellY) return false; //맵 바닥 아래

        //맵 안쪽 + 배드락 줄: 파낸 칸(블록 없음 + 뒷배경 타일 있음)만 가능. 하늘이 보이는 빈 칸은 불가
        if (cell.y <= ClimbAreaTopCellY)
        {
            return frontTilemap.GetTile(cell) == null && backTilemap.GetTile(cell) != null;
        }

        //배드락 위(지상 줄): surfaceClimbRows 줄 높이까지 허용
        return cell.y <= ClimbAreaTopCellY + surfaceClimbRows
            && frontTilemap.GetTile(cell) == null;
    }

    //현재 바닥에 닿아있는지 확인한다. 이동 방향으로 조금 앞당긴 위치에서 아래로 레이를 쏜다.
    private bool IsGrounded()
    {
        float directionX = Mathf.Sign(inputVec.x); //이동 방향 부호 (입력이 없으면 +1)
        Vector2 rayOrigin = new Vector2(collider.bounds.center.x + (directionX * LookAheadDistance), collider.bounds.center.y);
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, RayGroundDistance, groundLayer);
        return hit.collider != null;
    }
}
