using System.Collections;
using UnityEngine;

//엔딩 컷신 (엔딩 아이템 "운석 파괴"를 상점에서 산 즉시 재생). ShopUI가 찾아서 Play를 기다린다.
//컷신 오브젝트(root)를 켜고 Animator의 엔딩 상태를 처음부터 재생한 뒤, 마지막 장면을 그대로 둔 채
//엔딩 전용 암전 오브젝트(blackoutAnimator, 평소 암전과 같은 Blackout_Out 컨트롤러)를 컷신 위에서 재생한다.
//엔딩 암전은 root의 맨 아래 자식으로 두면 컷신 위에 그려진다. BlackoutFader는 붙이지 않는다 (GameManager가 하나만 찾음).
//컷신과 검은 화면은 끄지 않고 그대로 두며, 저장 후 씬 재로드로 사라진다 (새 일차는 밝은 화면에서 시작).
//끝 판정: 상태의 클립이 한 번 다 재생됨(반복 클립이 아닐 때) 또는 애니메이션 이벤트로 OnCutsceneFinished 호출.
public class EndingCutscene : MonoBehaviour
{
    [SerializeField] GameObject root;             //컷신 전체 (평소엔 꺼 둠). 상점보다 위에 그려지게 둘 것
    [SerializeField] Animator animator;           //컷신 애니메이션을 재생할 Animator
    [SerializeField] string stateName = "Ending"; //재생할 Animator 상태 이름
    [SerializeField] int layer = 0;               //그 상태가 있는 Animator 레이어
    [SerializeField] Animator blackoutAnimator;   //선택: 엔딩 암전 Animator (Image + Blackout_Out 컨트롤러, 평소엔 꺼 둠). 비우면 암전 없이 넘어간다

    bool finished;

    public bool IsReady => root != null && animator != null;

    //컷신을 재생하고 끝날 때까지 기다린다. (ShopUI → GameManager 코루틴 안에서 yield return으로 사용)
    public IEnumerator Play()
    {
        if (!IsReady)
        {
            Debug.LogError("[엔딩] EndingCutscene의 root / animator가 연결되지 않아 컷신을 건너뜁니다.");
            yield break;
        }

        root.SetActive(true);
        int hash = Animator.StringToHash(stateName);
        if (!animator.HasState(layer, hash))
        {
            Debug.LogError($"[엔딩] Animator에 '{stateName}' 상태가 없어 컷신을 건너뜁니다.");
            root.SetActive(false);
            yield break;
        }

        finished = false;
        animator.Play(hash, layer, 0f);
        Debug.Log("[엔딩] 컷신 재생");
        yield return null; //Play는 다음 갱신 때 반영되므로 한 프레임 기다린 뒤 상태를 읽는다

        while (!finished)
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(layer);
            //엔딩 상태를 벗어났거나(다음 상태로 넘어감) 반복 없는 클립이 끝까지 재생되면 끝
            if (info.shortNameHash != hash && !animator.IsInTransition(layer)) break;
            if (info.shortNameHash == hash && !info.loop && info.normalizedTime >= 1f) break;
            yield return null;
        }

        Debug.Log("[엔딩] 컷신 끝");

        //마지막 장면 위로 엔딩 암전 재생. 컷신과 암전은 끄지 않고 씬 재로드까지 둔다
        yield return PlayBlackout();
    }

    //엔딩 암전 오브젝트를 켜고 기본 상태를 0초부터 재생한 뒤 클립 길이만큼 실제 시간으로 기다린다 (BlackoutFader와 같은 방식)
    IEnumerator PlayBlackout()
    {
        if (blackoutAnimator == null)
        {
            Debug.LogWarning("[엔딩] blackoutAnimator가 연결되지 않아 암전 없이 넘어갑니다.");
            yield break;
        }

        blackoutAnimator.gameObject.SetActive(true);
        blackoutAnimator.updateMode = AnimatorUpdateMode.UnscaledTime; //timeScale과 무관하게 재생
        blackoutAnimator.Rebind();   //기본 상태 0초부터 다시 시작
        blackoutAnimator.Update(0f); //이번 프레임에 바로 반영

        float duration = GetClipLength(blackoutAnimator);
        yield return new WaitForSecondsRealtime(duration);
        Debug.Log($"[엔딩] 암전 끝 ({duration:F2}초)");
    }

    //컨트롤러의 클립 길이(여러 개면 가장 긴 것)를 Animator 속도로 나눈 값. 클립이 없으면 0
    static float GetClipLength(Animator target)
    {
        RuntimeAnimatorController controller = target.runtimeAnimatorController;
        if (controller == null)
        {
            Debug.LogWarning("[엔딩] 엔딩 암전 Animator에 컨트롤러가 없습니다.");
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
