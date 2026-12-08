using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

//플레이어 이동 담당: 좌우 이동, 벽타기(Shift), 앞/뒷모습 모델 전환, 바라보는 방향, Animator 파라미터 전달.
//일차 종료 연출(정산/암전) 중에는 입력을 받지 않는다.
public class PlayerManager : MonoBehaviour
{
    [SerializeField] CapsuleCollider2D collider; //플레이어의 콜라이더
    [SerializeField] Rigidbody2D rigid; //플레이어의 리지드바디
    [SerializeField] GameObject frontModel; //지상용(앞모습) 모델. Animator 컨트롤러: Mole_Front
    [SerializeField] GameObject backModel;  //벽타기용(뒷모습) 모델. Animator 컨트롤러: Mole_Back
    [SerializeField] bool facesLeftByDefault = true; //모델이 기본으로 왼쪽을 보고 있는지 (좌우가 반대로 나오면 체크 해제)
    [SerializeField] private LayerMask groundLayer; //바닥으로 인식할 레이어.
    [SerializeField] int surfaceClimbRows = 1; //맵 최상단 위로 벽타기가 가능한 줄 수 (1 = 지상 한 줄)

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
    private bool isFliped = false;
    bool isClimb = false;

    //애니메이터 파라미터 (Mole_Front: IsMoving/IsMining/MineSpeed, Mole_Back: MoveX/MoveY/IsMining/MineSpeed)
    static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    static readonly int IsMiningHash = Animator.StringToHash("IsMining");
    static readonly int MoveXHash = Animator.StringToHash("MoveX");
    static readonly int MoveYHash = Animator.StringToHash("MoveY");
    static readonly int MineSpeedHash = Animator.StringToHash("MineSpeed"); //채굴 상태들의 Speed 배율 파라미터
    const string FrontMineName = "Front_Mine"; //앞모습 기본 채굴 상태·클립 이름 (아래 단계를 하나도 쓸 수 없을 때 사용)
    const string BackMineName = "Back_Mine";   //벽타기(뒷모습) 기본 채굴 상태·클립 이름
    //다이너마이트 던지기 상태·클립 이름. Animator에 전환(transition)이 없어 코드가 직접 재생하고, 끝나면 대기 상태로 되돌린다.
    const string FrontThrowName = "Front_Throw";
    const string BackThrowName = "Back_Throw";
    const string FrontIdleName = "Front_Idle";
    const string BackIdleName = "Back_Idle";
    //벽타기 시작 점프 상태·클립 이름 (뒷모습 컨트롤러). 클립은 제자리에서 재생하고, 실제 위로 올라가는 이동은 코드가 한다.
    //던지기처럼 Animator에 전환이 없어 코드가 직접 재생하고, 끝나면 Back_Idle로 되돌린다.
    const string BackClimbJumpName = "Back_Jump";

    //벽타기 시작 점프: 클립 길이(자동) 동안 climbJumpHeight만큼 위로 올라간다. 위가 막히면 거기서 멈춘다.
    [Header("벽타기 시작 점프")]
    [SerializeField] float climbJumpHeight = 1f; //올라가는 높이 (월드 단위, 1 = 한 칸). 곡선 값 1일 때의 높이
    [SerializeField] AnimationCurve climbJumpCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f); //시간(0~1) → 높이 비율. 애니메이션 느낌에 맞춰 조절

    //채굴 애니메이션 한 단계. 채굴 시간이 maxTime(초) 이하이면 이 상태를 쓴다. 마지막 단계는 maxTime과 상관없이 그보다 느린 블록 전부.
    //상태 이름과 클립 이름이 같아야 한다 (클립 길이를 이름으로 찾는다).
    [System.Serializable]
    class MineAnimTier
    {
        public string state;
        public float maxTime;
        public MineAnimTier(string state, float maxTime) { this.state = state; this.maxTime = maxTime; }
    }

    //빠른 블록일수록 가볍게 한 번, 느린 블록일수록 크게 여러 번 친다.
    //고른 클립을 '채굴 시간 ÷ 클립 길이'(반올림, 최소 1)번 반복하고, 반복 전체가 채굴 시간과 같도록 속도를 맞춘다.
    [Header("채굴 애니메이션 (빠른 블록 → 느린 블록 순)")]
    [SerializeField] MineAnimTier[] frontMineTiers =
    {
        new MineAnimTier("Front_Mine_C", 0.4f), //가볍게 툭 (작은 스윙)
        new MineAnimTier("Front_Mine_A", 0.8f), //보통 스윙
        new MineAnimTier("Front_Mine_B", 0f),   //크게 휘두르기 (그보다 느린 블록 전부, 여러 번 반복)
    };
    [SerializeField] MineAnimTier[] backMineTiers =
    {
        new MineAnimTier("Back_Mine_A", 0.4f),  //가볍게 툭
        new MineAnimTier("Back_Mine", 0.8f),    //한 번 치기
        new MineAnimTier("Back_Mine_B", 0f),    //두 번 치기 (그보다 느린 블록 전부, 여러 번 반복)
    };

    Animator frontAnimator;
    Animator backAnimator;
    MiningController mining;
    BuffManager buffs; //커피 효과 (없으면 배율 1)

    //지금 반복 재생 중인 채굴 애니메이션 (한 번 끝날 때마다 처음부터 다시 재생)
    Animator mineAnimator;
    int mineStateHash;
    int mineHitsLeft; //남은 반복 횟수
    InputAction climbAction; //벽타기 키(Shift). 방향키 입력 시점에 눌림 상태를 확인한다

    //벽타기 시작 점프 진행 상태
    float climbJumpDuration; //클립 길이(초)
    float climbJumpElapsed;
    float climbJumpStartY;   //점프 시작 시 리지드바디 y

    void Start()
    {
        climbAction = GetComponent<PlayerInput>().actions["Climbing"];
        TileBreaker breaker = FindAnyObjectByType<TileBreaker>();
        frontTilemap = breaker.FrontTilemap;
        backTilemap = breaker.BackTilemap;
        generator = FindAnyObjectByType<RandomMapGenerator>();
        mining = FindAnyObjectByType<MiningController>();
        buffs = FindAnyObjectByType<BuffManager>();

        if (frontModel == null || backModel == null)
        {
            Debug.LogWarning("[플레이어] frontModel/backModel이 연결되지 않았습니다. 인스펙터에서 연결하세요.");
            return;
        }
        frontAnimator = frontModel.GetComponentInChildren<Animator>(true);
        backAnimator = backModel.GetComponentInChildren<Animator>(true);
        //벽타기 전환으로 모델이 애니메이션 도중에 꺼질 때 파츠를 기본 자세로 되돌린다.
        //(안 하면 중간 자세가 남은 채로 다시 켜지면서 그 자세가 새 기본값으로 기록되어 파츠 위치가 어긋난다. 인스펙터에 없는 설정)
        if (frontAnimator != null) frontAnimator.writeDefaultValuesOnDisable = true;
        if (backAnimator != null) backAnimator.writeDefaultValuesOnDisable = true;
        SetClimbModel(false);
        ApplyFlip(); //시작 방향도 같은 규칙으로 맞춘다 (뒷모습 모델의 반대 반전 포함)

        if (mining != null) mining.OnMiningStarted += OnMiningStarted;
    }

    void OnDestroy()
    {
        if (mining != null) mining.OnMiningStarted -= OnMiningStarted;
    }

    //애니메이터 컨트롤러에서 이름이 같은 클립의 길이(초)를 찾는다. 없으면 0 (속도 보정 꺼짐)
    float FindClipLength(Animator animator, string clipName)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return 0f;
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == clipName) return clip.length;
        }
        Debug.LogWarning($"[플레이어] '{clipName}' 클립을 찾지 못했습니다. 채굴 애니메이션 속도 보정이 꺼집니다.");
        return 0f;
    }

    //채굴이 (새로) 시작될 때마다 호출된다. 조준 칸이 바뀌어 다시 시작하는 경우도 포함.
    //현재 켜진 모델(지상=앞모습, 벽타기=뒷모습)에서 채굴 시간에 맞는 채굴 애니메이션을 골라 처음부터 재생한다.
    void OnMiningStarted(Vector3Int cell, float time)
    {
        if (time <= 0f) return;
        FaceCell(cell); //애니메이션을 재생하기 전에 채굴 방향으로 먼저 돌린다 (첫 프레임부터 올바른 방향으로)
        if (isClimb) PlayMine(backAnimator, backModel, backMineTiers, BackMineName, time);
        else PlayMine(frontAnimator, frontModel, frontMineTiers, FrontMineName, time);
    }

    void PlayMine(Animator animator, GameObject model, MineAnimTier[] tiers, string fallbackState, float time)
    {
        mineHitsLeft = 0;
        if (animator == null || model == null || !model.activeInHierarchy) return;

        //채굴 시간에 맞는 단계를 고른다. 컨트롤러에 없는 단계는 건너뛰고, 하나도 없으면 기본 채굴 상태를 쓴다.
        string state = PickMineState(animator, tiers, time) ?? fallbackState;
        int stateHash = Animator.StringToHash(state);
        if (!animator.HasState(0, stateHash))
        {
            Debug.LogWarning($"[플레이어] {animator.runtimeAnimatorController.name} 컨트롤러에 채굴 상태({state})가 없습니다.");
            return;
        }

        //느린 블록일수록 여러 번 친다: 클립 길이에 가장 가까운 속도가 되도록 반복 횟수를 정하고, 반복 전체를 채굴 시간에 맞춘다.
        float clipLength = FindClipLength(animator, state);
        int hits = 1;
        if (clipLength > 0f)
        {
            hits = Mathf.Max(1, Mathf.RoundToInt(time / clipLength));
            animator.SetFloat(MineSpeedHash, clipLength * hits / time);
        }

        animator.SetBool(IsMiningHash, true); //Play 직후 Mine→Idle 전환이 한 프레임 끼어드는 것을 방지
        animator.Play(stateHash, 0, 0f);

        mineAnimator = animator;
        mineStateHash = stateHash;
        mineHitsLeft = hits - 1;
    }

    //채굴 시간 이하의 maxTime을 가진 첫 단계 (없으면 마지막 단계). 컨트롤러에 상태가 없는 단계는 건너뛴다. 쓸 수 있는 단계가 없으면 null.
    static string PickMineState(Animator animator, MineAnimTier[] tiers, float time)
    {
        if (tiers == null) return null;
        string picked = null;
        for (int i = 0; i < tiers.Length; i++)
        {
            MineAnimTier tier = tiers[i];
            if (tier == null || string.IsNullOrEmpty(tier.state)) continue;
            if (!animator.HasState(0, Animator.StringToHash(tier.state)))
            {
                Debug.LogWarning($"[플레이어] {animator.runtimeAnimatorController.name} 컨트롤러에 채굴 상태({tier.state})가 없어 건너뜁니다.");
                continue;
            }
            picked = tier.state;
            if (i < tiers.Length - 1 && time <= tier.maxTime) break;
        }
        return picked;
    }

    //채굴 애니메이션이 한 번 끝나면, 남은 횟수만큼 처음부터 다시 재생한다. (넘친 시간은 다음 회차로 이어서 타이밍이 밀리지 않게)
    void UpdateMineRepeat()
    {
        if (mineHitsLeft <= 0 || mineAnimator == null) return;
        if (mining == null || !mining.IsMining || !mineAnimator.isActiveAndEnabled)
        {
            mineHitsLeft = 0;
            return;
        }

        AnimatorStateInfo info = mineAnimator.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash != mineStateHash || info.normalizedTime < 1f) return;

        mineHitsLeft--;
        mineAnimator.Play(mineStateHash, 0, Mathf.Min(info.normalizedTime - 1f, 0.99f));
    }

    //일차 종료 연출(정산/암전) 중에는 입력을 받지 않고 멈춘다.
    public bool InputLocked => GameManager.Instance != null && !GameManager.Instance.IsPlaying;

    //다이너마이트를 던지는 중 (던지기 시작 ~ 폭발). 이동·벽타기·상호작용 입력을 받지 않는다.
    public bool IsThrowing { get; private set; }

    //벽타기 시작 점프 중. 던지기처럼 이동·채굴·상호작용·다이너마이트 입력을 받지 않는다.
    public bool IsClimbJumping { get; private set; }

    //효과음용 (AudioManager가 읽음). 지상에서 걷는 중 / 벽타기 중 실제로 움직이는 중
    public bool IsWalking { get; private set; }
    public bool IsClimbMoving { get; private set; }

    //다이너마이트 던지기 애니메이션을 처음부터 재생하고, 끝날 때까지 이동을 멈춘다 (지상 = 앞모습, 벽타기 = 뒷모습).
    //재생 시간(초)을 반환한다. 상태나 클립을 찾지 못하면 0 (바로 폭발). 끝나면 반드시 EndThrow를 부를 것.
    public float BeginThrow()
    {
        IsThrowing = true;
        mineHitsLeft = 0; //채굴 애니메이션 반복 중지

        Animator animator = isClimb ? backAnimator : frontAnimator;
        string state = isClimb ? BackThrowName : FrontThrowName;
        if (animator == null || !animator.isActiveAndEnabled) return 0f;

        int stateHash = Animator.StringToHash(state);
        if (!animator.HasState(0, stateHash))
        {
            Debug.LogWarning($"[플레이어] {animator.runtimeAnimatorController.name} 컨트롤러에 던지기 상태({state})가 없습니다.");
            return 0f;
        }
        animator.SetBool(IsMiningHash, false);
        animator.Play(stateHash, 0, 0f);
        return FindClipLength(animator, state);
    }

    //던지기가 끝났을 때(폭발 후) 호출한다. 이동 입력을 다시 받고, 애니메이션을 대기 상태로 되돌린다.
    public void EndThrow()
    {
        if (!IsThrowing) return;
        IsThrowing = false;

        Animator animator = isClimb ? backAnimator : frontAnimator;
        int idleHash = Animator.StringToHash(isClimb ? BackIdleName : FrontIdleName);
        if (animator != null && animator.isActiveAndEnabled && animator.HasState(0, idleHash)) animator.Play(idleHash, 0, 0f);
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
        UpdateMineRepeat();
        if (IsClimbJumping) //점프 이동은 FixedUpdate에서 처리
        {
            IsWalking = false;
            IsClimbMoving = false;
            return;
        }

        if (InputLocked || IsThrowing) //일차 종료 연출 중, 다이너마이트 던지는 중
        {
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
            if (climbTime <= 0 && IsGrounded()) ExitClimb(); //바닥에 닿으면 벽타기 종료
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

        UpdateFacing();
        UpdateAnimation(walking, climbMove);

        if (climbTime > 0) { climbTime -= Time.deltaTime; }
    }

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
        UpdateFacing();
        ClimbCheck(); //Shift를 먼저 누른 경우 방향키 입력 시점에 벽타기를 시작한다
    }

    //벽타기 여부에 따라 앞모습/뒷모습 모델 중 하나만 켠다.
    void SetClimbModel(bool climbing)
    {
        if (frontModel == null || backModel == null) return;
        frontModel.SetActive(!climbing);
        backModel.SetActive(climbing);

        if (climbing && backAnimator != null)
        {
            backAnimator.SetFloat(MoveXHash, 0f);
            backAnimator.SetFloat(MoveYHash, 0f);
            backAnimator.SetBool(IsMiningHash, false);
        }
    }

    //활성화된 모델의 애니메이터에만 파라미터를 보낸다.
    //채굴 중이면 걷기/벽타기 이동보다 채굴 애니메이션이 우선이다 (트랜지션에서 처리).
    void UpdateAnimation(bool walking, Vector2 climbMove)
    {
        //효과음 상태 (벽타기 중 바닥에서 좌우로 움직여도 벽타기 소리)
        IsWalking = !isClimb && walking;
        IsClimbMoving = isClimb && (walking || climbMove != Vector2.zero);

        if (isClimb)
        {
            if (backAnimator == null) return;
            backAnimator.SetFloat(MoveXHash, climbMove.x);
            backAnimator.SetFloat(MoveYHash, climbMove.y);
            backAnimator.SetBool(IsMiningHash, mining != null && mining.IsMining);
        }
        else
        {
            if (frontAnimator == null) return;
            frontAnimator.SetBool(IsMovingHash, walking);
            frontAnimator.SetBool(IsMiningHash, mining != null && mining.IsMining);
        }
    }

    //바라보는 방향을 정한다.
    //채굴 중이면(지상·벽타기 모두) 채굴 중인 칸 쪽을 본다 (바로 위/아래 칸이면 방향 유지). 걷는 중이어도 채굴 방향이 우선.
    //그 외에는 좌우 입력 방향을 본다. 채굴이 끝나면 다시 입력 방향으로 돌아온다.
    void UpdateFacing()
    {
        if (mining != null && mining.IsMining)
        {
            FaceCell(mining.LockedCell);
        }
        else if (inputVec.x != 0)
        {
            SetFacing(inputVec.x > 0);
        }
    }

    //해당 칸이 플레이어 칸의 왼쪽/오른쪽이면 그쪽을 본다. 같은 열(바로 위/아래)이면 방향 유지.
    void FaceCell(Vector3Int cell)
    {
        int dx = cell.x - frontTilemap.WorldToCell(this.transform.position).x;
        if (dx != 0) SetFacing(dx > 0);
    }

    //right: true면 오른쪽, false면 왼쪽을 보게 한다. (isFliped == true가 오른쪽)
    void SetFacing(bool right)
    {
        if (isFliped == right) return;
        isFliped = right;
        ApplyFlip();
    }

    //본(bone) 리깅 모델이라 flipX 대신 모델 루트의 localScale.x로 좌우를 뒤집는다.
    void ApplyFlip()
    {
        float sign = (isFliped == facesLeftByDefault) ? -1f : 1f;
        FlipModel(frontModel, sign);
        FlipModel(backModel, -sign); //뒷모습 모델은 앞모습과 기본 방향이 반대라 반대로 뒤집는다
    }

    void FlipModel(GameObject model, float sign)
    {
        if (model == null) return;
        Vector3 s = model.transform.localScale;
        s.x = Mathf.Abs(s.x) * sign;
        model.transform.localScale = s;
    }

    //PlayerInput 이벤트: Player/Climbing (Move에서도 호출)
    //Shift와 방향키가 함께 눌려 있으면 벽타기를 시작한다. 두 키를 누르는 순서는 상관없다.
    //(임시) 벽타기 시작은 위 방향 입력(y > 0)일 때만 된다. 시작하면 위로 뛰어오르는 점프를 먼저 한다.
    public void ClimbCheck()
    {
        if (InputLocked || IsThrowing || IsClimbJumping) return;
        if (climbAction == null || climbAction.ReadValue<float>() <= 0f || inputVec == Vector2.zero) return;
        if (backTilemap.WorldToCell(this.transform.position).y > generator.TopCellY) return; //지상(맵 최상단 위)에서는 벽타기를 시작할 수 없다
        if (!isClimb)
        {
            if (inputVec.y <= 0f) return; //(임시) 위 방향으로만 벽타기 시작
            climbTime = 1f; //벽타기 시작 후 1초 동안은 바닥에 닿아도 벽타기가 끝나지 않는다 (점프가 있으면 점프가 끝난 뒤 다시 채운다)
            isClimb = true;
            SetClimbModel(true);
            rigid.gravityScale = 0;
            rigid.linearVelocity = Vector2.zero; //낙하 중에 시작해도 남은 속도로 흘러가지 않게
            Debug.Log("[플레이어] 벽타기 시작");
            BeginClimbJump();
        }
    }

    //벽타기 시작 점프: 제자리 점프 애니메이션을 재생하고, 클립 길이 동안 코드가 위로 올린다.
    //상태나 클립을 찾지 못하면 점프 없이 바로 벽타기.
    void BeginClimbJump()
    {
        if (backAnimator == null || !backAnimator.isActiveAndEnabled) return;
        int stateHash = Animator.StringToHash(BackClimbJumpName);
        if (!backAnimator.HasState(0, stateHash))
        {
            Debug.LogWarning($"[플레이어] {backAnimator.runtimeAnimatorController.name} 컨트롤러에 점프 상태({BackClimbJumpName})가 없어 점프 없이 벽타기를 시작합니다.");
            return;
        }
        float length = FindClipLength(backAnimator, BackClimbJumpName);
        if (length <= 0f) return;

        IsClimbJumping = true;
        climbJumpDuration = length;
        climbJumpElapsed = 0f;
        climbJumpStartY = rigid.position.y;
        mineHitsLeft = 0; //채굴 애니메이션 반복 중지 (채굴 자체는 MiningController가 IsClimbJumping을 보고 취소)
        backAnimator.SetBool(IsMiningHash, false);
        backAnimator.Play(stateHash, 0, 0f);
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
        int idleHash = Animator.StringToHash(BackIdleName);
        if (backAnimator != null && backAnimator.isActiveAndEnabled && backAnimator.HasState(0, idleHash)) backAnimator.Play(idleHash, 0, 0f);
        Debug.Log("[플레이어] 벽타기 점프 끝");
    }

    //벽타기를 끝내고 일반 상태(앞모습, 중력 1)로 되돌린다.
    void ExitClimb()
    {
        if (!isClimb) return;
        IsClimbJumping = false; //점프 도중 순간이동(구조 등)으로 끝나는 경우
        isClimb = false;
        SetClimbModel(false);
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

    //벽타기 중 해당 위치(월드 좌표)로 이동할 수 있는지 판정한다.
    bool CanClimbTo(Vector3 worldPos)
    {
        Vector3Int cell = backTilemap.WorldToCell(worldPos);

        if (cell.x < generator.LeftCellX || cell.x > generator.RightCellX) return false; //맵 가로 범위 밖
        if (cell.y < generator.BottomCellY) return false; //맵 바닥 아래

        //맵 안쪽: 파낸 칸(블록 없음 + 뒷배경 타일 있음)만 가능. 하늘이 보이는 빈 칸은 불가
        if (cell.y <= generator.TopCellY)
        {
            return frontTilemap.GetTile(cell) == null && backTilemap.GetTile(cell) != null;
        }

        //맵 최상단 위(지상 줄): surfaceClimbRows 줄 높이까지 허용
        return cell.y <= generator.TopCellY + surfaceClimbRows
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
