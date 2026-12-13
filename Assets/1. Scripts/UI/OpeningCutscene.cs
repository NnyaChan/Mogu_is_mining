using System;
using System.Collections;
using UnityEngine;

//시작 컷신. 새로하기로 새 파일을 만들어 게임 씬에 들어왔을 때만 한 번 재생하고, 끝나면 튜토리얼이 시작된다.
//재생 방식과 인스펙터 연결은 CutscenePlayer 참고. 엔딩과 달리 암전이 끝나면 컷신을 없애고 검은 화면을 서서히 걷어 게임을 보여 준다.
//TitleMenu가 게임을 시작할 때 Requested로 재생 여부를 알려 준다. 이어하기, 다음 일차, MainScene 바로 실행에서는 재생하지 않는다.
//재생 중에는 GameManager 상태가 Cutscene이라 이동·채굴·아이템이 막힌다. 설정 창(ESC)은 열 수 있고, 열려 있는 동안 컷신이 멈춘다.
//(항상 켜져 있는 오브젝트에 붙이고, 컷신 오브젝트(root)는 평소에 꺼 둔다)
public class OpeningCutscene : CutscenePlayer
{
    [SerializeField] float revealSeconds = 0.5f; //컷신이 끝난 뒤 걷히고 게임 화면이 보일 때까지의 시간(초)

    //새로하기로 시작하면 true. 게임 씬이 열릴 때 한 번 읽고 꺼진다
    public static bool Requested { get; set; }

    //이번 씬에서 재생할 예정이거나 재생 중인가. Awake에서 정해지므로 다른 스크립트는 Start부터 읽을 수 있다
    public bool IsActive { get; private set; }

    //컷신이 끝나 게임 화면이 다 보일 때 (재생에 실패해 건너뛸 때도 불린다)
    public event Action OnFinished;

    protected override string LogTag => "시작 컷신";

    void Reset() { stateName = "Opne"; } //컴포넌트를 처음 붙일 때의 기본값 (Opne.controller의 상태 이름)

    void Awake()
    {
        IsActive = Requested;
        Requested = false;
        if (root != null) root.SetActive(false);
    }

    void Start()
    {
        if (IsActive) StartCoroutine(PlayRoutine());
    }

    IEnumerator PlayRoutine()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null) gm.BeginCutscene();

        yield return Play();
        if (root != null && root.activeSelf) yield return Reveal(); //재생하지 못했으면 root가 꺼져 있다

        if (gm != null) gm.EndCutscene();
        IsActive = false;
        OnFinished?.Invoke();
    }

    //화면이 완전히 검을 때 컷신을 먼저 없애고, 검은 화면만 서서히 걷어 게임 화면을 보여 준 뒤 끈다
    IEnumerator Reveal()
    {
        HideCutsceneBehindBlackout();
        if (!root.TryGetComponent(out CanvasGroup group)) group = root.AddComponent<CanvasGroup>();
        for (float t = 0f; t < revealSeconds; t += Time.deltaTime)
        {
            group.alpha = 1f - t / revealSeconds;
            yield return null;
        }
        root.SetActive(false);
        group.alpha = 1f;
    }
}
