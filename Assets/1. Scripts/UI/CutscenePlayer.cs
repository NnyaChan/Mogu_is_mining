using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//컷신 재생 공통 부분 (EndingCutscene, OpeningCutscene이 상속한다. 이 스크립트는 직접 붙이지 않는다)
//컷신 오브젝트(root)를 켜고 Animator의 컷신 상태를 처음부터 재생한 뒤, 마지막 장면을 그대로 둔 채
//컷신 전용 암전 오브젝트(blackoutAnimator, 평소 암전과 같은 Blackout_Out 컨트롤러)를 컷신 위에서 재생한다.
//암전은 root의 맨 아래 자식으로 두면 컷신 위에 그려진다. BlackoutFader는 붙이지 않는다 (GameManager가 하나만 찾음).
//끝 판정: 상태의 클립이 한 번 다 재생됨(반복 클립이 아닐 때) 또는 애니메이션 이벤트로 OnCutsceneFinished 호출.
//설정 창으로 게임이 멈춘 동안(GameManager.IsPaused)은 컷신과 암전도 멈춘다 (Animator 업데이트 모드와 관계없이 speed를 0으로).
//스킵: 컷신 재생 중 스페이스바(PlayerInput Player/Climbing → OnSkipInput)를 skipHoldSeconds 동안 꾹 누르면 컷신을 멈추고 바로 암전으로 넘어간다.
//누르는 동안 skipGauge(Image, Filled)가 차오르고, 떼면 다시 줄어든다. 멈춘 동안(설정 창)은 차지 않는다.
public abstract class CutscenePlayer : MonoBehaviour
{
    [SerializeField] protected GameObject root;   //컷신 전체 (평소엔 꺼 둠). 다른 UI보다 위에 그려지게 둘 것
    [SerializeField] Animator animator;           //컷신 애니메이션을 재생할 Animator
    [SerializeField] protected string stateName;  //재생할 Animator 상태 이름
    [SerializeField] int layer = 0;               //그 상태가 있는 Animator 레이어
    [SerializeField] Animator blackoutAnimator;   //선택: 컷신 암전 Animator (Image + Blackout_Out 컨트롤러, 평소엔 꺼 둠). 비우면 암전 없이 넘어간다

    [Header("스킵 (스페이스바 꾹 누르기)")]
    [SerializeField] float skipHoldSeconds = 1.5f;   //이만큼 누르고 있으면 스킵 (초, 실제 시간)
    [SerializeField] float skipDrainSpeed = 2f;      //뗐을 때 게이지가 줄어드는 속도 (차오르는 속도의 배수)
    [SerializeField] GameObject skipUI;              //선택: 스킵 안내·게이지 묶음 (평소엔 꺼 둠). 컷신 재생 중에만 켠다
    [SerializeField] Image skipGauge;                //선택: 차오르는 게이지 이미지. Image Type은 Filled로 (아니면 코드가 Filled로 바꾼다)
    [SerializeField] bool showSkipOnlyWhileHolding;  //켜면 skipUI를 게이지가 0보다 클 때만 보여 준다

    protected abstract string LogTag { get; } //디버그 로그의 시스템명

    bool finished;
    bool skipHeld;      //스페이스바를 누르고 있는가
    float skipProgress; //0~1, 1이 되면 스킵

    void OnEnable()
    {
        SetSkipUI(false, 0f);
    }

    //PlayerInput 이벤트: Player/Climbing (스페이스바). 두 컷신 컴포넌트 모두 연결한다 (누름 상태만 기억하고, 컷신 재생 중에만 읽는다)
    //Value 타입 액션이라 누르면 started·performed, 떼면 canceled가 온다
    public void OnSkipInput(InputAction.CallbackContext context)
    {
        if (context.canceled) skipHeld = false;
        else if (context.performed) skipHeld = context.ReadValue<float>() > 0f;
    }

    public bool IsReady => root != null && animator != null;

    //컷신과 암전을 재생하고 끝날 때까지 기다린다. (코루틴 안에서 yield return으로 사용)
    public IEnumerator Play()
    {
        if (!IsReady)
        {
            Debug.LogError($"[{LogTag}] {GetType().Name}의 root / animator가 연결되지 않아 컷신을 건너뜁니다.");
            yield break;
        }

        root.SetActive(true);
        int hash = Animator.StringToHash(stateName);
        if (!animator.HasState(layer, hash))
        {
            Debug.LogError($"[{LogTag}] Animator에 '{stateName}' 상태가 없어 컷신을 건너뜁니다.");
            root.SetActive(false);
            yield break;
        }

        finished = false;
        skipProgress = 0f;
        animator.Play(hash, layer, 0f);
        Debug.Log($"[{LogTag}] 컷신 재생");
        yield return null; //Play는 다음 갱신 때 반영되므로 한 프레임 기다린 뒤 상태를 읽는다

        float speed = animator.speed;
        bool skipped = false;
        while (!finished)
        {
            if (IsGamePaused)
            {
                animator.speed = 0f; //설정 창이 열려 있는 동안 멈춘다
                yield return null;
                continue;
            }
            animator.speed = speed;

            if (UpdateSkip())
            {
                skipped = true;
                break;
            }

            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(layer);
            //컷신 상태를 벗어났거나(다음 상태로 넘어감) 반복 없는 클립이 끝까지 재생되면 끝
            if (info.shortNameHash != hash && !animator.IsInTransition(layer)) break;
            if (info.shortNameHash == hash && !info.loop && info.normalizedTime >= 1f) break;
            yield return null;
        }
        SetSkipUI(false, 0f);

        if (skipped)
        {
            animator.speed = 0f; //스킵한 장면에서 멈춘 채 암전한다 (암전 뒤에서 컷신이 계속 흘러가지 않게)
            Debug.Log($"[{LogTag}] 컷신 스킵");
        }
        else
        {
            animator.speed = speed;
            Debug.Log($"[{LogTag}] 컷신 끝");
        }

        //마지막 장면 위로 암전 재생. 컷신과 암전은 끄지 않는다 (이후 처리는 자식 클래스나 부른 쪽이 정한다)
        yield return PlayBlackout();
        animator.speed = speed;
    }

    //스페이스바를 누르는 동안 게이지를 채우고, 떼면 줄인다. 다 차면 true
    bool UpdateSkip()
    {
        float hold = Mathf.Max(0.01f, skipHoldSeconds);
        float delta = Time.unscaledDeltaTime / hold;
        skipProgress = skipHeld
            ? skipProgress + delta
            : skipProgress - delta * skipDrainSpeed;
        skipProgress = Mathf.Clamp01(skipProgress);

        SetSkipUI(true, skipProgress);
        return skipProgress >= 1f;
    }

    //스킵 UI 표시·게이지 갱신
    void SetSkipUI(bool show, float progress)
    {
        if (skipGauge != null)
        {
            if (skipGauge.type != Image.Type.Filled) skipGauge.type = Image.Type.Filled;
            skipGauge.fillAmount = progress;
        }
        if (skipUI != null)
        {
            bool visible = show && (!showSkipOnlyWhileHolding || progress > 0f);
            if (skipUI.activeSelf != visible) skipUI.SetActive(visible);
        }
    }

    //컷신 암전 오브젝트를 켜고 기본 상태를 0초부터 재생한 뒤 클립 길이만큼 실제 시간으로 기다린다 (BlackoutFader와 같은 방식)
    IEnumerator PlayBlackout()
    {
        if (blackoutAnimator == null)
        {
            Debug.LogWarning($"[{LogTag}] blackoutAnimator가 연결되지 않아 암전 없이 넘어갑니다.");
            yield break;
        }

        blackoutAnimator.gameObject.SetActive(true);
        blackoutAnimator.updateMode = AnimatorUpdateMode.UnscaledTime; //timeScale과 무관하게 재생
        blackoutAnimator.Rebind();   //기본 상태 0초부터 다시 시작
        blackoutAnimator.Update(0f); //이번 프레임에 바로 반영

        float duration = GetClipLength(blackoutAnimator);
        float speed = blackoutAnimator.speed;
        //WaitForSecondsRealtime 대신 직접 센다: 설정 창이 열려 있는 동안은 암전도 멈추고 시간도 세지 않는다
        for (float elapsed = 0f; elapsed < duration; )
        {
            bool paused = IsGamePaused;
            blackoutAnimator.speed = paused ? 0f : speed;
            if (!paused) elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        blackoutAnimator.speed = speed;
        Debug.Log($"[{LogTag}] 암전 끝 ({duration:F2}초)");
    }

    static bool IsGamePaused => GameManager.Instance != null && GameManager.Instance.IsPaused;

    //암전으로 화면이 다 가려진 뒤, 암전만 남기고 컷신 그림을 모두 끈다. (검은 화면을 걷을 때 컷신이 비치지 않게)
    //암전이 연결되지 않았으면 가려 줄 것이 없으므로 그대로 둔다.
    protected void HideCutsceneBehindBlackout()
    {
        if (blackoutAnimator == null) return;
        animator.enabled = false; //컷신 애니메이션이 그림을 다시 켜지 않게
        foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
        {
            if (!graphic.transform.IsChildOf(blackoutAnimator.transform)) graphic.enabled = false;
        }
    }

    //컨트롤러의 클립 길이(여러 개면 가장 긴 것)를 Animator 속도로 나눈 값. 클립이 없으면 0
    float GetClipLength(Animator target)
    {
        RuntimeAnimatorController controller = target.runtimeAnimatorController;
        if (controller == null)
        {
            Debug.LogWarning($"[{LogTag}] 컷신 암전 Animator에 컨트롤러가 없습니다.");
            return 0f;
        }

        float length = 0f;
        foreach (AnimationClip clip in controller.animationClips)
        {
            if (clip != null) length = Mathf.Max(length, clip.length);
        }
        float speed = target.speed > 0f ? target.speed : 1f;
        return length / speed;
    }

    //선택: 컷신 클립의 마지막에 애니메이션 이벤트로 연결하면 그 순간 끝난다 (반복 클립이면 반드시 필요)
    public void OnCutsceneFinished()
    {
        finished = true;
    }
}
