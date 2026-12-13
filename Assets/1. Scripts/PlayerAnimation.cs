using UnityEngine;
using UnityEngine.Tilemaps;

//플레이어 애니메이션 담당: 앞/뒷모습 모델 전환, 좌우 반전, Animator 파라미터 전달,
//채굴 애니메이션(채굴 시간에 맞는 단계 고르기·반복 재생), 던지기·대기·벽타기 점프 클립 재생,
//곡괭이 단계에 따른 Weapon 스프라이트 교체(ItemCatalog.pickaxeSprites)와 마법봉(Lv6) 전용 채굴 애니메이션.
//이동·벽타기 상태는 PlayerManager가 정하고, 이 스크립트는 그 결과를 받아 보여주기만 한다. (PlayerManager와 같은 오브젝트에 붙인다)
public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] GameObject frontModel; //지상용(앞모습) 모델. Animator 컨트롤러: Mole_Front
    [SerializeField] GameObject backModel;  //벽타기용(뒷모습) 모델. Animator 컨트롤러: Mole_Back
    [SerializeField] bool facesLeftByDefault = true; //모델이 기본으로 왼쪽을 보고 있는지 (좌우가 반대로 나오면 체크 해제)
    [Tooltip("벽타기 던지기(Back_Throw)를 재생하는 동안만 뒷모습 모델의 좌우를 뒤집는다. 던지는 방향이 반대로 나오면 이 값을 바꾼다")]
    [SerializeField] bool flipBackThrow = true; //Back_Throw 클립은 다른 뒷모습 클립과 좌우가 반대로 보여 던지는 동안만 뒤집는다

    //손에 든 도구. 곡괭이 단계가 바뀌면 ItemCatalog.pickaxeSprites의 스프라이트로 바뀐다. 비워 두면 각 모델 아래에서 이름이 "Weapon"인 오브젝트를 찾는다
    [Header("손에 든 도구 (비우면 모델 아래 'Weapon' 오브젝트 자동 검색)")]
    [SerializeField] SpriteRenderer frontWeapon;
    [SerializeField] SpriteRenderer backWeapon;
    const string WeaponObjectName = "Weapon";

    //던지기 애니메이션에서 손에 든 다이너마이트. 던질 때 ItemCatalog.dynamiteSprites의 그 단계 스프라이트로 바뀐다.
    //비워 두면 각 모델 아래에서 이름이 dynamiteObjectName인 오브젝트를 찾는다 (던지기 클립이 이 이름으로 움직이므로 이름을 바꾸면 클립도 같이 맞춰야 한다)
    [Header("던질 때 손에 든 다이너마이트 (비우면 모델 아래에서 이름으로 자동 검색)")]
    [SerializeField] SpriteRenderer frontDynamite;
    [SerializeField] SpriteRenderer backDynamite;
    [SerializeField] string dynamiteObjectName = "Lv.1_Dynamite_0";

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
    //벽타기 시작 점프 상태·클립 이름 (뒷모습 컨트롤러). 클립은 제자리에서 재생하고, 실제 위로 올라가는 이동은 PlayerManager가 한다.
    //던지기처럼 Animator에 전환이 없어 코드가 직접 재생하고, 끝나면 Back_Idle로 되돌린다.
    const string BackClimbJumpName = "Back_Jump";
    //마법봉(Lv6) 채굴 상태·클립 이름. 곡괭이 채굴 단계 대신 이것을 재생한다.
    //채굴 시간과 상관없이 클립 원래 속도로 재생하며, 한 번 재생되는 동안 블록이 여러 개 부서져도 처음부터 다시 틀지 않는다.
    //한 바퀴가 끝났을 때 계속 캐는 중이면 다시 재생하고, 채굴 버튼을 떼면 바로 대기 상태로 되돌린다.
    //전환이 없어 코드가 직접 재생한다. 앞모습은 클립 하나를 좌우 공용으로 쓴다 (좌우는 다른 애니메이션처럼 모델 반전으로 처리)
    const string FrontMagicName = "R_Front_Magic";
    const string BackMagicName = "Back_Magic";
    //빠른 채굴 상태·클립 이름. 채굴 시간에 맞추려면 maxMineAnimSpeed보다 빠르게 틀어야 하는 블록에서 재생한다.
    //마법봉과 같은 방식: 채굴 시간과 상관없이 원래 속도로, 재생 중에 블록이 여러 개 부서져도 이어서 재생, 버튼을 떼면 대기 상태로.
    const string FrontMineFastName = "Front_Mine_Fast";
    const string BackMineFastName = "Back_Mine_Fast";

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

    //채굴 시간에 맞추려면 클립을 이 배율보다 빠르게 틀어야 하는 블록은 채굴 단계 대신 빠른 채굴 애니메이션(Mine_Fast)을 원래 속도로 재생한다.
    //너무 빠르게 틀면 프레임이 건너뛰어져 동작이 제대로 보이지 않기 때문. 1 = 클립 원래 속도까지만 허용. 마법봉에는 적용하지 않는다.
    [Tooltip("채굴 애니메이션을 이 배율보다 빠르게 재생해야 하는 블록은 Mine_Fast를 채굴 시간과 상관없이 원래 속도로 재생한다 (1 = 원래 속도). 0 이하면 제한 없음")]
    [SerializeField] float maxMineAnimSpeed = 2f;

    Animator frontAnimator;
    Animator backAnimator;
    MiningController mining;
    Tilemap frontTilemap; //채굴 칸 방향 계산용 (TileBreaker에서 가져옴)
    TileBreaker breaker;  //채굴 버튼을 누르고 있는지 확인용 (마법봉 애니메이션 종료)

    bool isClimb = false;  //지금 뒷모습(벽타기) 모델이 켜져 있는지
    bool isFliped = false; //true면 오른쪽을 보는 중
    bool backThrowFlipped = false; //벽타기 던지기 중이라 뒷모습 모델을 평소와 반대로 뒤집어 둔 상태인지

    //지금 반복 재생 중인 채굴 애니메이션 (한 번 끝날 때마다 처음부터 다시 재생)
    Animator mineAnimator;
    int mineStateHash;
    int mineHitsLeft; //남은 반복 횟수
    bool mineAnimFast; //지금 채굴은 너무 빨라 빠른 채굴 애니메이션(Mine_Fast)을 쓴다 (Animator에 IsMining을 보내지 않음)
    //마지막으로 OnMiningStarted가 온 칸 (시간이 걸리는 채굴). 부서진 칸이 이것이 아니면 즉시 채굴(채굴 시간 0)로 본다
    bool hasTimedCell;
    Vector3Int timedCell;

    //지금 채굴 시간과 상관없이 원래 속도로 재생 중인 채굴 애니메이션 (마법봉 또는 Mine_Fast). 없으면 null
    Animator loopAnimator;
    int loopStateHash;
    int loopPlayedFrame = -1; //그 상태를 Play한 프레임 (그 프레임에는 Animator 상태 정보가 아직 바뀌지 않았으므로 검사하지 않는다)
    bool loopActivity;        //지금 바퀴가 재생되는 동안 채굴(시작·파괴)이 있었는가. 있었으면 바퀴가 끝날 때 다시 재생한다

    int appliedWeaponLevel = -1; //Weapon 스프라이트를 마지막으로 맞춘 곡괭이 단계 (-1 = 아직 안 맞춤)

    //던지기 중 다이너마이트 이미지가 마지막으로 보였던 위치 (스프라이트 중앙). 폭발 위치로 쓴다.
    //이미지는 클립 끝(폭발)보다 먼저 꺼지므로, 보이는 동안 매 프레임 기록해 둔다.
    bool trackingDynamite;       //PlayThrow ~ PlayIdle 사이
    bool hasDynamitePosition;    //이번 던지기에서 이미지가 한 번이라도 보였는가
    Vector3 lastDynamitePosition;

    //지금 곡괭이 단계 (MiningController와 같은 기준: PlayerData.pickaxeLevel, GameManager가 없으면 1)
    int PickaxeLevel => mining != null ? mining.ToolLevel : 1;

    //지금 켜진 모델의 애니메이터 (지상 = 앞모습, 벽타기 = 뒷모습)
    Animator ActiveAnimator => isClimb ? backAnimator : frontAnimator;

    void Awake()
    {
        if (frontModel == null || backModel == null)
        {
            Debug.LogWarning("[플레이어] frontModel/backModel이 연결되지 않았습니다. PlayerAnimation 인스펙터에서 연결하세요.");
            return;
        }
        frontAnimator = frontModel.GetComponentInChildren<Animator>(true);
        backAnimator = backModel.GetComponentInChildren<Animator>(true);
        //벽타기 전환으로 모델이 애니메이션 도중에 꺼질 때 파츠를 기본 자세로 되돌린다.
        //(안 하면 중간 자세가 남은 채로 다시 켜지면서 그 자세가 새 기본값으로 기록되어 파츠 위치가 어긋난다. 인스펙터에 없는 설정)
        if (frontAnimator != null) frontAnimator.writeDefaultValuesOnDisable = true;
        if (backAnimator != null) backAnimator.writeDefaultValuesOnDisable = true;
        if (frontWeapon == null) frontWeapon = FindWeapon(frontModel);
        if (backWeapon == null) backWeapon = FindWeapon(backModel);
        if (frontDynamite == null) frontDynamite = FindSpriteRenderer(frontModel, dynamiteObjectName);
        if (backDynamite == null) backDynamite = FindSpriteRenderer(backModel, dynamiteObjectName);
        SetClimbModel(false);
        ApplyFlip(); //시작 방향도 같은 규칙으로 맞춘다 (뒷모습 모델의 반대 반전 포함)
    }

    void Start()
    {
        breaker = FindAnyObjectByType<TileBreaker>();
        if (breaker != null) frontTilemap = breaker.FrontTilemap;
        mining = FindAnyObjectByType<MiningController>();
        if (mining != null)
        {
            mining.OnMiningStarted += OnMiningStarted;
            mining.OnBlockBroken += OnBlockBroken;
        }
    }

    void OnDestroy()
    {
        if (mining != null)
        {
            mining.OnMiningStarted -= OnMiningStarted;
            mining.OnBlockBroken -= OnBlockBroken;
        }
    }

    void Update()
    {
        UpdateWeaponSprite();
        UpdateMineRepeat();
        UpdateLoop();
    }

    //Animator가 그 프레임의 자세를 적용한 뒤에 읽어야 하므로 LateUpdate
    void LateUpdate()
    {
        TrackDynamite();
    }

    // ───────── 손에 든 도구 (Weapon) ─────────

    //모델 아래(자식의 자식 포함)에서 이름이 Weapon인 오브젝트의 SpriteRenderer를 찾는다. 없으면 경고 후 null
    static SpriteRenderer FindWeapon(GameObject model) => FindSpriteRenderer(model, WeaponObjectName);

    //모델 아래(자식의 자식 포함)에서 이름이 objectName인 오브젝트의 SpriteRenderer를 찾는다. 없으면 경고 후 null
    static SpriteRenderer FindSpriteRenderer(GameObject model, string objectName)
    {
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == objectName && t.TryGetComponent(out SpriteRenderer renderer)) return renderer;
        }
        Debug.LogWarning($"[플레이어] {model.name} 아래에 SpriteRenderer가 있는 '{objectName}' 오브젝트가 없습니다. PlayerAnimation 인스펙터에 직접 연결하세요.");
        return null;
    }

    //던질 다이너마이트 단계(1~3)에 맞게 앞·뒷모습의 손에 든 다이너마이트 스프라이트를 바꾼다.
    void ApplyDynamiteSprite(int level)
    {
        ItemCatalog catalog = GameManager.Instance != null ? GameManager.Instance.ItemCatalog : null;
        if (catalog == null) return; //GameManager 없이 테스트 중: 프리팹에 넣어 둔 스프라이트 그대로
        Sprite sprite = catalog.GetDynamiteSprite(level);
        if (sprite == null)
        {
            Debug.LogWarning($"[플레이어] ItemCatalog의 다이너마이트 Lv{level} 스프라이트가 비어 있어 던지기 스프라이트를 바꾸지 않았습니다.");
            return;
        }
        if (frontDynamite != null) frontDynamite.sprite = sprite;
        if (backDynamite != null) backDynamite.sprite = sprite;
    }

    //던지는 중이면 지금 켜진 모델의 다이너마이트 이미지가 보일 때마다 위치를 기록한다 (클립이 m_IsActive로 껐다 켰다 한다).
    void TrackDynamite()
    {
        if (!trackingDynamite) return;
        SpriteRenderer renderer = isClimb ? backDynamite : frontDynamite;
        if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.sprite == null) return;
        lastDynamitePosition = renderer.bounds.center;
        hasDynamitePosition = true;
    }

    //이번 던지기에서 다이너마이트 이미지가 마지막으로 보였던 위치. 한 번도 보이지 않았으면(이미지·클립 없음) false.
    public bool TryGetThrownDynamitePosition(out Vector3 position)
    {
        position = lastDynamitePosition;
        return hasDynamitePosition;
    }

    //곡괭이 단계가 바뀌면 (다음 날 배송, DebugMode 조정 포함) 앞·뒷모습 Weapon 스프라이트를 그 단계의 것으로 바꾼다.
    void UpdateWeaponSprite()
    {
        int level = PickaxeLevel;
        if (level == appliedWeaponLevel) return;
        appliedWeaponLevel = level;

        ItemCatalog catalog = GameManager.Instance != null ? GameManager.Instance.ItemCatalog : null;
        if (catalog == null) return; //GameManager 없이 테스트 중: 씬에 넣어 둔 스프라이트 그대로
        Sprite sprite = catalog.GetPickaxeSprite(level);
        if (sprite == null)
        {
            Debug.LogWarning($"[플레이어] ItemCatalog의 곡괭이 Lv{level} 스프라이트가 비어 있어 Weapon 스프라이트를 바꾸지 않았습니다.");
            return;
        }
        if (frontWeapon != null) frontWeapon.sprite = sprite;
        if (backWeapon != null) backWeapon.sprite = sprite;
        Debug.Log($"[플레이어] 손에 든 도구: 곡괭이 Lv{level} ({sprite.name})");
    }

    // ───────── 모델 전환 · 이동 파라미터 ─────────

    //벽타기 여부에 따라 앞모습/뒷모습 모델 중 하나만 켠다.
    public void SetClimbModel(bool climbing)
    {
        isClimb = climbing;
        loopAnimator = null; //꺼지는 모델의 마법봉·빠른 채굴 애니메이션은 더 챙기지 않는다
        SetBackThrowFlip(false); //던지는 도중 순간이동(구조 등)으로 모델이 바뀌는 경우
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

    //활성화된 모델의 애니메이터에만 이동·채굴 파라미터를 보낸다.
    //채굴 중이면 걷기/벽타기 이동보다 채굴 애니메이션이 우선이다 (트랜지션에서 처리).
    //단, 너무 빨라 Mine_Fast를 쓰는 채굴과 마법봉 채굴(전용 애니메이션을 코드가 직접 재생)은 IsMining을 보내지 않는다.
    //walking: 지상에서 걷는 중, climbMove: 벽타기 중 실제로 움직이는 축 (절댓값)
    public void SetMoveParams(bool walking, Vector2 climbMove)
    {
        bool isMining = mining != null && mining.IsMining && !mineAnimFast && !mining.IsMagicWand;
        if (isClimb)
        {
            if (backAnimator == null) return;
            backAnimator.SetFloat(MoveXHash, climbMove.x);
            backAnimator.SetFloat(MoveYHash, climbMove.y);
            backAnimator.SetBool(IsMiningHash, isMining);
        }
        else
        {
            if (frontAnimator == null) return;
            frontAnimator.SetBool(IsMovingHash, walking);
            frontAnimator.SetBool(IsMiningHash, isMining);
        }
    }

    // ───────── 바라보는 방향 ─────────

    //바라보는 방향을 정한다.
    //채굴 중이면(지상·벽타기 모두) 채굴 중인 칸 쪽을 본다 (바로 위/아래 칸이면 방향 유지). 걷는 중이어도 채굴 방향이 우선.
    //그 외에는 좌우 입력 방향(inputX)을 본다. 채굴이 끝나면 다시 입력 방향으로 돌아온다.
    public void UpdateFacing(float inputX)
    {
        if (mining != null && mining.IsMining)
        {
            FaceCell(mining.LockedCell);
        }
        else if (inputX != 0)
        {
            SetFacing(inputX > 0);
        }
    }

    //해당 칸이 플레이어 칸의 왼쪽/오른쪽이면 그쪽을 본다. 같은 열(바로 위/아래)이면 방향 유지.
    void FaceCell(Vector3Int cell)
    {
        if (frontTilemap == null) return;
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
        FlipModel(backModel, backThrowFlipped ? sign : -sign); //뒷모습 모델은 앞모습과 기본 방향이 반대라 반대로 뒤집는다 (벽타기 던지기 중에는 다시 반대로)
    }

    //벽타기 던지기 동안만 뒷모습 모델의 좌우를 뒤집는다. 바라보는 방향(isFliped)은 그대로라 끝나면 원래 방향으로 돌아온다.
    void SetBackThrowFlip(bool flipped)
    {
        if (backThrowFlipped == flipped) return;
        backThrowFlipped = flipped;
        ApplyFlip();
    }

    static void FlipModel(GameObject model, float sign)
    {
        if (model == null) return;
        Vector3 s = model.transform.localScale;
        s.x = Mathf.Abs(s.x) * sign;
        model.transform.localScale = s;
    }

    // ───────── 채굴 애니메이션 ─────────

    //채굴이 (새로) 시작될 때마다 호출된다. 조준 칸이 바뀌어 다시 시작하는 경우도 포함.
    //현재 켜진 모델(지상=앞모습, 벽타기=뒷모습)에서 채굴 시간에 맞는 채굴 애니메이션을 골라 처음부터 재생한다.
    void OnMiningStarted(Vector3Int cell, float time)
    {
        mineAnimFast = false;
        hasTimedCell = true; //이 칸이 부서질 때는 OnBlockBroken에서 애니메이션을 다시 고르지 않는다
        timedCell = cell;
        if (time <= 0f) return;
        FaceCell(cell); //애니메이션을 재생하기 전에 채굴 방향으로 먼저 돌린다 (첫 프레임부터 올바른 방향으로)
        if (mining.IsMagicWand) //마법봉: 채굴 시간과 상관없이 전용 애니메이션 (이미 재생 중이면 이어서)
        {
            loopActivity = true;
            StartLoop(MagicStateName, "마법봉");
            return;
        }
        if (isClimb) PlayMine(backAnimator, backModel, backMineTiers, BackMineName, time);
        else PlayMine(frontAnimator, frontModel, frontMineTiers, FrontMineName, time);
    }

    //곡괭이로 블록이 부서질 때.
    //즉시 캐지는 블록(채굴 시간 0)은 MiningController가 OnMiningStarted 없이 바로 부수므로 여기서 애니메이션을 시작·연장한다.
    // - 마법봉: 마법봉 애니메이션
    // - 곡괭이: 가장 빠른 경우이므로 빠른 채굴 애니메이션(Mine_Fast)
    void OnBlockBroken(Vector3Int cell)
    {
        if (!mining.BreakingWithTool) return; //다이너마이트 등은 무시
        bool instant = !(hasTimedCell && timedCell == cell); //OnMiningStarted로 시작한 칸이 아니면 즉시 채굴
        hasTimedCell = false;

        if (mining.IsMagicWand)
        {
            FaceCell(cell);
            loopActivity = true;
            StartLoop(MagicStateName, "마법봉");
            return;
        }
        if (!instant) return; //시간이 걸린 채굴은 OnMiningStarted에서 이미 애니메이션을 골랐다

        FaceCell(cell);
        mineAnimFast = true;
        Animator animator = ActiveAnimator;
        if (animator != null) animator.SetBool(IsMiningHash, false);
        loopActivity = true;
        StartLoop(isClimb ? BackMineFastName : FrontMineFastName, "빠른 채굴");
    }

    void PlayMine(Animator animator, GameObject model, MineAnimTier[] tiers, string fallbackState, float time)
    {
        mineHitsLeft = 0;
        if (animator == null || model == null || !model.activeInHierarchy) { loopAnimator = null; return; }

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
            bool capped = maxMineAnimSpeed > 0f;
            hits = Mathf.Max(1, Mathf.RoundToInt(time / clipLength));
            //반복 횟수 때문에 속도 상한을 넘으면 횟수를 줄인다
            while (capped && hits > 1 && clipLength * hits / time > maxMineAnimSpeed) hits--;
            float speed = clipLength * hits / time;

            //한 번만 쳐도 상한보다 빨라야 하면 빠른 채굴 애니메이션(Mine_Fast)을 채굴 시간과 상관없이 원래 속도로 재생한다.
            //이미 재생 중이면 처음부터 다시 틀지 않고 이어간다 (블록 파괴·이펙트는 MiningController/BlockBreakEffect가 그대로 처리)
            if (capped && speed > maxMineAnimSpeed)
            {
                mineAnimFast = true;
                animator.SetBool(IsMiningHash, false);
                loopActivity = true;
                string fastState = animator == backAnimator ? BackMineFastName : FrontMineFastName;
                if (!StartLoop(fastState, "빠른 채굴"))
                    Debug.Log($"[플레이어] 채굴 시간 {time:F2}초가 짧은데 {fastState} 상태가 없어 채굴 애니메이션 생략 ({state} ×{speed:0.#} > ×{maxMineAnimSpeed:0.#})");
                return;
            }
            animator.SetFloat(MineSpeedHash, speed);
        }

        loopAnimator = null; //마법봉·빠른 채굴 애니메이션 대신 이 채굴 단계를 재생한다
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

    //지금 켜진 모델의 마법봉 상태 이름 (앞모습은 좌우 공용 클립 하나)
    string MagicStateName => isClimb ? BackMagicName : FrontMagicName;

    //채굴 시간과 상관없이 원래 속도로 도는 채굴 애니메이션(마법봉 / Mine_Fast)을 지금 켜진 모델에서 시작한다.
    //이미 같은 상태를 재생 중이면 처음부터 다시 틀지 않고 이어간다 (애니메이션 한 번 동안 블록이 여러 개 부서져도 됨).
    //클립 원래 속도(MineSpeed = 1)로 재생한다 (Animator에서 그 상태의 Speed Multiplier에 MineSpeed가 연결돼 있어도 1배속이 되도록).
    //label: 로그에 쓸 이름. 상태가 없어 재생하지 못하면 false.
    bool StartLoop(string state, string label)
    {
        Animator animator = ActiveAnimator;
        int stateHash = Animator.StringToHash(state);
        if (loopAnimator != null && loopAnimator == animator && loopStateHash == stateHash) return true; //재생 중: 이어서

        mineHitsLeft = 0;
        loopAnimator = null;
        GameObject model = isClimb ? backModel : frontModel;
        if (animator == null || model == null || !model.activeInHierarchy) return false;

        if (!animator.HasState(0, stateHash))
        {
            Debug.LogWarning($"[플레이어] {animator.runtimeAnimatorController.name} 컨트롤러에 {label} 상태({state})가 없습니다.");
            return false;
        }

        animator.SetFloat(MineSpeedHash, 1f);
        animator.SetBool(IsMiningHash, false); //곡괭이 채굴 단계 상태로 넘어가지 않도록
        animator.Play(stateHash, 0, 0f);
        loopAnimator = animator;
        loopStateHash = stateHash;
        loopPlayedFrame = Time.frameCount;
        loopActivity = false; //이 바퀴를 시작하게 한 채굴은 이 바퀴가 보여준다
        return true;
    }

    //마법봉 / Mine_Fast 애니메이션 관리 (전환이 없는 상태라 코드가 직접 처리한다)
    // - 다른 상태(던지기·점프 등)로 바뀌었으면 손을 뗀다
    // - 채굴 버튼을 떼면 재생 도중이라도 바로 대기 상태로 되돌린다
    // - 한 바퀴가 끝났을 때 그동안 채굴이 있었거나 아직 캐는 중이면 다시 재생, 아니면 대기 상태로 되돌린다
    void UpdateLoop()
    {
        if (loopAnimator == null) return;
        if (!loopAnimator.isActiveAndEnabled) { loopAnimator = null; return; }

        //버튼을 뗐으면 바로 종료 (TileBreaker가 없으면 채굴 중인지로 판단)
        bool pressed = breaker != null ? breaker.IsMinePressed : (mining != null && mining.IsMining);
        if (!pressed) { StopLoop(); return; }

        if (Time.frameCount == loopPlayedFrame) return; //Play한 프레임에는 상태 정보가 아직 이전 상태
        AnimatorStateInfo info = loopAnimator.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash != loopStateHash) { loopAnimator = null; return; }

        if (info.normalizedTime < 1f) return;

        bool keepGoing = loopActivity || (mining != null && mining.IsMining && (mining.IsMagicWand || mineAnimFast));
        if (keepGoing)
        {
            loopActivity = false;
            loopAnimator.Play(loopStateHash, 0, Mathf.Min(info.normalizedTime - 1f, 0.99f)); //넘친 시간은 다음 바퀴로 이어서
            loopPlayedFrame = Time.frameCount;
            return;
        }

        StopLoop();
    }

    //마법봉 / Mine_Fast 애니메이션을 끝내고 대기 상태로 되돌린다.
    //이미 다른 상태(던지기·점프 등)로 바뀌었으면 건드리지 않는다 (Play한 프레임은 상태 정보가 아직 이전 상태라 그대로 되돌린다)
    void StopLoop()
    {
        Animator animator = loopAnimator;
        loopAnimator = null;
        if (animator == null || !animator.isActiveAndEnabled) return;
        if (Time.frameCount != loopPlayedFrame && animator.GetCurrentAnimatorStateInfo(0).shortNameHash != loopStateHash) return;

        int idleHash = Animator.StringToHash(animator == backAnimator ? BackIdleName : FrontIdleName);
        if (animator.HasState(0, idleHash)) animator.Play(idleHash, 0, 0f);
    }

    // ───────── 직접 재생하는 클립 (던지기 · 대기 · 벽타기 점프) ─────────

    //다이너마이트 던지기 애니메이션을 처음부터 재생한다 (지상 = 앞모습, 벽타기 = 뒷모습).
    //level: 던지는 다이너마이트 단계(1~3). 손에 든 다이너마이트 스프라이트를 그 단계의 것으로 바꾼다.
    //재생 시간(초)을 반환한다. 상태나 클립을 찾지 못하면 0.
    public float PlayThrow(int level)
    {
        ApplyDynamiteSprite(level);
        trackingDynamite = true; //이번 던지기의 이미지 위치를 새로 기록한다
        hasDynamitePosition = false;
        mineHitsLeft = 0; //채굴 애니메이션 반복 중지
        loopAnimator = null;
        Animator animator = ActiveAnimator;
        string state = isClimb ? BackThrowName : FrontThrowName;
        if (animator == null || !animator.isActiveAndEnabled) return 0f;

        int stateHash = Animator.StringToHash(state);
        if (!animator.HasState(0, stateHash))
        {
            Debug.LogWarning($"[플레이어] {animator.runtimeAnimatorController.name} 컨트롤러에 던지기 상태({state})가 없습니다.");
            return 0f;
        }
        SetBackThrowFlip(isClimb && flipBackThrow);
        animator.SetBool(IsMiningHash, false);
        animator.Play(stateHash, 0, 0f);
        return FindClipLength(animator, state);
    }

    //지금 켜진 모델을 대기 상태로 되돌린다 (던지기·점프처럼 전환이 없는 클립이 끝났을 때).
    public void PlayIdle()
    {
        trackingDynamite = false; //던지기가 끝났다 (대기 자세로 돌아가며 이미지 위치가 바뀌기 전에 기록 중지)
        SetBackThrowFlip(false);
        Animator animator = ActiveAnimator;
        int idleHash = Animator.StringToHash(isClimb ? BackIdleName : FrontIdleName);
        if (animator != null && animator.isActiveAndEnabled && animator.HasState(0, idleHash)) animator.Play(idleHash, 0, 0f);
    }

    //벽타기 시작 점프 애니메이션(뒷모습, 제자리)을 처음부터 재생한다. SetClimbModel(true) 다음에 부를 것.
    //클립 길이(초)를 반환한다. 상태나 클립을 찾지 못하면 0 (재생하지 않음 → 점프 없이 바로 벽타기).
    public float PlayClimbJump()
    {
        if (backAnimator == null || !backAnimator.isActiveAndEnabled) return 0f;
        int stateHash = Animator.StringToHash(BackClimbJumpName);
        if (!backAnimator.HasState(0, stateHash))
        {
            Debug.LogWarning($"[플레이어] {backAnimator.runtimeAnimatorController.name} 컨트롤러에 점프 상태({BackClimbJumpName})가 없어 점프 없이 벽타기를 시작합니다.");
            return 0f;
        }
        float length = FindClipLength(backAnimator, BackClimbJumpName);
        if (length <= 0f) return 0f;

        mineHitsLeft = 0; //채굴 애니메이션 반복 중지 (채굴 자체는 MiningController가 IsClimbJumping을 보고 취소)
        loopAnimator = null;
        backAnimator.SetBool(IsMiningHash, false);
        backAnimator.Play(stateHash, 0, 0f);
        return length;
    }

    //애니메이터 컨트롤러에서 이름이 같은 클립의 길이(초)를 찾는다. 없으면 0
    static float FindClipLength(Animator animator, string clipName)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return 0f;
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == clipName) return clip.length;
        }
        Debug.LogWarning($"[플레이어] '{clipName}' 클립을 찾지 못했습니다.");
        return 0f;
    }
}
