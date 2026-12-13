using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

//1일차 튜토리얼. 단계마다 안내 오브젝트를 켜고 끄고 가이드창 문구를 바꾼다. (MainScene에 하나 둔다)
//흐름: 이동 안내 → 광산 입장 → 땅 파기 → 3칸 내려감 → 벽타기 → 벽에 붙음 → 아이템 안내(가이드창 이동) → 클릭
//      → 랜턴 안내(가이드창 원래 위치) → 클릭 → 침대 안내(가이드창 가운데) → 클릭 → 끝
//새 파일로 시작해 시작 컷신(OpeningCutscene)이 재생되면 컷신이 끝난 뒤 시작한다.
//단계는 앞으로만 간다. 2일차부터는 안내 오브젝트를 모두 끄고 아무것도 하지 않는다. (세이브에 따로 저장하지 않음)
//클릭은 PlayerInput의 Player/Mine 이벤트에 OnClick을 연결해 받는다 (TileBreaker.Mine과 함께).
public class TutorialManager : MonoBehaviour
{
    enum Step { Move, Dig, Climb, Item, Lantern, Bed, Done }

    [Header("안내 오브젝트 (씬에 배치, 켜짐/꺼짐 상태는 코드가 정한다)")]
    [SerializeField] GameObject wasdHint;        //WASD 안내
    [SerializeField] GameObject arrowHint;       //화살표 안내
    [SerializeField] GameObject guideWindow;     //가이드창
    [SerializeField] TMP_Text guideText;         //가이드창 문구
    [SerializeField] GameObject digClickHint;    //땅 파기 단계 마우스 클릭 유도
    [SerializeField] GameObject itemClickHint;   //아이템 단계 마우스 클릭 유도 (인벤토리 위치)
    [SerializeField] GameObject spaceHint;       //스페이스바 안내
    [SerializeField] GameObject itemHighlight;   //아이템 강조 테두리
    [SerializeField] GameObject lanternHighlight; //랜턴 강조 테두리

    [Header("가이드창 위치 이동 (빈 오브젝트. 비우면 옮기지 않는다)")]
    [SerializeField] Transform guideItemAnchor;   //아이템 안내 단계에서 가이드창을 옮길 위치. 다음 단계에서 원래 위치로 돌아온다
    [SerializeField] Transform guideCenterAnchor; //침대 안내 단계에서 가이드창을 옮길 위치

    [Header("진행 조건")]
    [SerializeField] int digDepth = 3; //1층 최상단 줄(깊이 0)에서 이 줄 수만큼 내려가면 벽타기 안내

    [Header("가이드 문구")]
    [SerializeField] string digMessage = "땅을 파고 아래로 내려가세요.";
    [SerializeField] string climbMessage = "스페이스바를 눌러 벽을 타고 올라가세요.";
    [SerializeField] string itemMessage = "클릭을 통해 아이템을 사용할 수 있습니다.";
    [SerializeField] string lanternMessage = "랜턴의 배터리가 다 떨어지기 전 지상으로 올라오세요";
    [SerializeField] string bedMessage = "침대에서 하루를 마무리 할 수 있습니다";

    ZoneDetector zone;
    PlayerManager player;
    OpeningCutscene opening; //시작 컷신 (없으면 바로 시작)

    Step step = Step.Done;
    bool active; //1일차 튜토리얼 진행 중
    Vector3 guideHomePosition; //가이드창 원래 위치 (씬에 배치된 위치)

    int lastClickAdvanceFrame = -1; //클릭으로 단계를 넘긴 프레임

    //클릭해야 넘어가는 단계(아이템·랜턴·침대) 중에는 곡괭이 채굴을 막는다 (TileBreaker가 읽는다)
    //클릭으로 튜토리얼이 끝난 그 프레임도 막는다: TileBreaker가 같은 클릭을 나중에 받아도 채굴이 시작되지 않게
    public bool BlocksMining =>
        (active && (step == Step.Item || step == Step.Lantern || step == Step.Bed))
        || Time.frameCount == lastClickAdvanceFrame;

    //튜토리얼 진행 중(시작 ~ 침대 안내 클릭)에는 랜턴이 닳지 않는다 (LanternManager가 읽는다)
    public bool IsActive => active;

    //1일차에 광산에 처음 들어가기 전(이동 안내 단계)에는 침대를 쓸 수 없다 (Bed가 읽는다)
    public bool BlocksBed => active && step == Step.Move;

    void Awake()
    {
        zone = FindAnyObjectByType<ZoneDetector>();
        player = FindAnyObjectByType<PlayerManager>();
        opening = FindAnyObjectByType<OpeningCutscene>();
        if (zone == null) Debug.LogWarning("[튜토리얼] 씬에 ZoneDetector가 없어 광산 입장·깊이를 알 수 없습니다.");
        if (player == null) Debug.LogWarning("[튜토리얼] 씬에 PlayerManager가 없어 벽타기를 알 수 없습니다.");
    }

    void OnEnable()
    {
        if (zone != null) zone.OnInMineChanged += OnInMineChanged;
    }

    void OnDisable()
    {
        if (zone != null) zone.OnInMineChanged -= OnInMineChanged;
        if (opening != null) opening.OnFinished -= Begin;
    }

    void Start()
    {
        HideAll();
        if (guideWindow != null) guideHomePosition = guideWindow.transform.position;

        if (opening != null && opening.IsActive) opening.OnFinished += Begin; //컷신이 끝나면 시작
        else Begin();
    }

    void Begin()
    {
        active = GameManager.Instance != null && GameManager.Instance.Day == 1;
        if (active) Enter(Step.Move);
    }

    void Update()
    {
        if (!active) return;

        switch (step)
        {
            case Step.Dig:
                if (zone != null && zone.InMine && zone.Depth >= digDepth) Enter(Step.Climb);
                break;
            case Step.Climb:
                //점프가 끝나고 벽에 붙은 순간 = 벽타기 성공
                if (player != null && player.IsClimbing && !player.IsClimbJumping) Enter(Step.Item);
                break;
        }
    }

    void OnInMineChanged(bool inMine)
    {
        if (active && inMine && step == Step.Move) Enter(Step.Dig);
    }

    //PlayerInput 이벤트: Player/Mine (마우스 좌클릭). 누른 순간 한 번만 처리한다.
    public void OnClick(InputAction.CallbackContext context)
    {
        if (!active || !context.started) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return; //설정 창·일차 종료 중 클릭은 무시

        switch (step)
        {
            case Step.Item:
                AdvanceByClick(Step.Lantern); //어디를 눌러도 넘어간다
                break;
            case Step.Lantern:
                AdvanceByClick(Step.Bed);
                break;
            case Step.Bed:
                AdvanceByClick(Step.Done);
                break;
        }
    }

    //클릭으로 다음 단계에 들어간다 (이 클릭은 채굴로 쓰지 않는다)
    void AdvanceByClick(Step next)
    {
        lastClickAdvanceFrame = Time.frameCount;
        Enter(next);
    }

    //단계에 들어갈 때 안내 오브젝트를 정리한다
    void Enter(Step next)
    {
        step = next;
        Debug.Log($"[튜토리얼] 단계: {next}");

        switch (next)
        {
            case Step.Move:
                SetActive(wasdHint, true);
                SetActive(arrowHint, true);
                break;

            case Step.Dig:
                SetActive(wasdHint, false);
                SetActive(arrowHint, false);
                ShowGuide(digMessage);
                SetActive(digClickHint, true);
                break;

            case Step.Climb:
                ShowGuide(climbMessage);
                SetActive(digClickHint, false);
                SetActive(spaceHint, true);
                break;

            case Step.Item:
                ShowGuide(itemMessage);
                SetActive(spaceHint, false);
                SetActive(itemHighlight, true);
                SetActive(itemClickHint, true);
                MoveGuide(guideItemAnchor);
                break;

            case Step.Lantern:
                ShowGuide(lanternMessage);
                if (guideWindow != null) guideWindow.transform.position = guideHomePosition; //아이템 단계에서 옮긴 위치 되돌리기
                SetActive(itemHighlight, false);
                SetActive(itemClickHint, false);
                SetActive(lanternHighlight, true);
                break;

            case Step.Bed:
                ShowGuide(bedMessage);
                SetActive(lanternHighlight, false);
                MoveGuide(guideCenterAnchor);
                break;

            case Step.Done:
                HideAll();
                active = false;
                break;
        }
    }

    void ShowGuide(string message)
    {
        if (guideText != null) guideText.text = message;
        SetActive(guideWindow, true);
    }

    //가이드창을 앵커 위치로 옮긴다 (앵커가 비어 있으면 그대로)
    void MoveGuide(Transform anchor)
    {
        if (guideWindow != null && anchor != null) guideWindow.transform.position = anchor.position;
    }

    void HideAll()
    {
        SetActive(wasdHint, false);
        SetActive(arrowHint, false);
        SetActive(guideWindow, false);
        SetActive(digClickHint, false);
        SetActive(itemClickHint, false);
        SetActive(spaceHint, false);
        SetActive(itemHighlight, false);
        SetActive(lanternHighlight, false);
    }

    static void SetActive(GameObject obj, bool value)
    {
        if (obj != null && obj.activeSelf != value) obj.SetActive(value);
    }
}
