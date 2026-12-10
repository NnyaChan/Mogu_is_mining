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
    //마법봉(Lv6) 채굴 상태·클립 이름. 곡괭이 채굴 단계 대신 이것을 채굴 시간에 맞춰 한 번 재생한다.
    //전환이 없어 코드가 직접 재생하고, 채굴이 끝나면 대기 상태로 되돌린다. 앞모습은 바라보는 방향(왼쪽 L / 오른쪽 R)에 따라 고른다.
    const int MagicWandLevel = BlockCatalog.ToolLevelCount; //마법봉 = 마지막 곡괭이 단계
    const string FrontMagicLeftName = "L_Front_Magic";
    const string FrontMagicRightName = "R_Front_Magic";
    const string BackMagicName = "Back_Magic";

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
    Tilemap frontTilemap; //채굴 칸 방향 계산용 (TileBreaker에서 가져옴)

    bool isClimb = false;  //지금 뒷모습(벽타기) 모델이 켜져 있는지
    bool isFliped = false; //true면 오른쪽을 보는 중

    //지금 반복 재생 중인 채굴 애니메이션 (한 번 끝날 때마다 처음부터 다시 재생)
    Animator mineAnimator;
    int mineStateHash;
    int mineHitsLeft; //남은 반복 횟수

    //지금 재생 중인 마법봉 채굴 애니메이션 (채굴이 끝나면 대기 상태로 되돌린다). 없으면 null
    Animator magicAnimator;
    int magicStateHash;

    int appliedWeaponLevel = -1; //Weapon 스프라이트를 마지막으로 맞춘 곡괭이 단계 (-1 = 아직 안 맞춤)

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
        TileBreaker breaker = FindAnyObjectByType<TileBreaker>();
        if (breaker != null) frontTilemap = breaker.FrontTilemap;
        mining = FindAnyObjectByType<MiningController>();
        if (mining != null) mining.OnMiningStarted += OnMiningStarted;
    }

    void OnDestroy()
    {
        if (mining != null) mining.OnMiningStarted -= OnMiningStarted;
    }

    void Update()
    {
        UpdateWeaponSprite();
        UpdateMineRepeat();
        UpdateMagicEnd();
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
        magicAnimator = null; //꺼지는 모델의 마법봉 애니메이션은 더 챙기지 않는다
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
    //walking: 지상에서 걷는 중, climbMove: 벽타기 중 실제로 움직이는 축 (절댓값)
    public void SetMoveParams(bool walking, Vector2 climbMove)
    {
        bool isMining = mining != null && mining.IsMining;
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
        FlipModel(backModel, -sign); //뒷모습 모델은 앞모습과 기본 방향이 반대라 반대로 뒤집는다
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
        if (time <= 0f) return;
        FaceCell(cell); //애니메이션을 재생하기 전에 채굴 방향으로 먼저 돌린다 (첫 프레임부터 올바른 방향으로)
        if (PickaxeLevel >= MagicWandLevel) //마법봉: 전용 애니메이션 (앞모습은 바라보는 방향으로 L/R)
        {
            if (isClimb) PlayMagic(backAnimator, backModel, BackMagicName, time);
            else PlayMagic(frontAnimator, frontModel, isFliped ? FrontMagicRightName : FrontMagicLeftName, time);
            return;
        }
        if (isClimb) PlayMine(backAnimator, backModel, backMineTiers, BackMineName, time);
        else PlayMine(frontAnimator, frontModel, frontMineTiers, FrontMineName, time);
    }

    void PlayMine(Animator animator, GameObject model, MineAnimTier[] tiers, string fallbackState, float time)
    {
        mineHitsLeft = 0;
        magicAnimator = null;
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

    //마법봉 채굴 애니메이션을 처음부터 한 번 재생한다. 클립 전체가 채굴 시간과 같도록 속도를 맞춘다.
    //(속도는 MineSpeed 파라미터로 바꾸므로, Animator에서 이 상태의 Speed Multiplier에 MineSpeed가 연결돼 있어야 한다)
    void PlayMagic(Animator animator, GameObject model, string state, float time)
    {
        mineHitsLeft = 0;
        magicAnimator = null;
        if (animator == null || model == null || !model.activeInHierarchy) return;

        int stateHash = Animator.StringToHash(state);
        if (!animator.HasState(0, stateHash))
        {
            Debug.LogWarning($"[플레이어] {animator.runtimeAnimatorController.name} 컨트롤러에 마법봉 상태({state})가 없습니다.");
            return;
        }

        float clipLength = FindClipLength(animator, state);
        if (clipLength > 0f) animator.SetFloat(MineSpeedHash, clipLength / time);

        animator.SetBool(IsMiningHash, true);
        animator.Play(stateHash, 0, 0f);
        magicAnimator = animator;
        magicStateHash = stateHash;
    }

    //마법봉 상태는 전환이 없으므로, 채굴이 끝나면(블록 파괴·버튼 뗌·취소) 대기 상태로 직접 되돌린다.
    //그 사이 다른 상태(던지기 등)로 바뀌었으면 건드리지 않는다.
    void UpdateMagicEnd()
    {
        if (magicAnimator == null) return;
        if (mining != null && mining.IsMining) return;

        Animator animator = magicAnimator;
        magicAnimator = null;
        if (!animator.isActiveAndEnabled) return;
        if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash != magicStateHash) return;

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
        mineHitsLeft = 0; //채굴 애니메이션 반복 중지
        magicAnimator = null;
        Animator animator = ActiveAnimator;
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

    //지금 켜진 모델을 대기 상태로 되돌린다 (던지기·점프처럼 전환이 없는 클립이 끝났을 때).
    public void PlayIdle()
    {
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
        magicAnimator = null;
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
