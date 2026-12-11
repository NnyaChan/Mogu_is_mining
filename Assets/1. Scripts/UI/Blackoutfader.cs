using System;
using System.Collections;
using UnityEngine;

//화면 암전 연출. 이 스크립트는 '항상 켜져 있는' 오브젝트(예: Canvas)에 붙이고,
//검은 Image의 CanvasGroup(비활성 상태여도 됨)을 fadeGroup에, 암전 애니메이션 Animator를 animator에 연결한다.
//하루 종료 시 animator의 기본 상태(Entry에 연결된 상태)를 처음부터 끝까지 재생한 뒤 까마귀를 날리고,
//까마귀가 다 지나가면 끝난다. 검은 화면은 켜진 채 남아 이어지는 정산·상점 화면의 배경이 되고,
//새 일차는 씬 재로드로 바로 밝은 화면에서 시작한다.
//정산·상점 화면이 검은 화면 위에 보이려면, Canvas 안에서 암전 오브젝트가 정산·상점 화면보다 위(앞 순서)에 있어야 한다.
//Animator가 없으면 암전 없이 바로 넘어간다.
public class BlackoutFader : MonoBehaviour
{
    [SerializeField] CanvasGroup fadeGroup;   //암전용 검은 Image의 CanvasGroup (켜고 끄기, 클릭 막기, 까마귀 부모)
    [SerializeField] Animator animator;       //암전 애니메이션 Animator (fadeGroup 오브젝트 또는 그 자식). 기본 상태를 재생한다
    [SerializeField] CrowFlyby crowPrefab;    //선택: 암전 때 화면을 가로지르는 까마귀 (Crow 프리팹)

    //까마귀가 날아가기 시작할 때. AudioManager가 까마귀 울음소리를 낸다
    public event Action OnCrowSpawned;

    void Awake()
    {
        fadeGroup.gameObject.SetActive(false);
        if (animator != null) animator.updateMode = AnimatorUpdateMode.UnscaledTime; //timeScale과 무관하게 재생
    }

    //암전 애니메이션이 끝까지 재생된 뒤 까마귀를 날려 보내고, 까마귀가 화면 밖으로 나갈 때까지 기다린다.
    //withCrow가 false면 까마귀 없이 암전 애니메이션만 재생하고 끝난다. (획득액이 0인 날)
    public IEnumerator FadeOut(bool withCrow = true)
    {
        fadeGroup.gameObject.SetActive(true);
        fadeGroup.alpha = 1f;
        fadeGroup.blocksRaycasts = true; //암전 중 마우스 클릭이 아래로 새지 않게

        if (animator == null)
        {
            Debug.LogWarning("[암전] animator가 연결되지 않아 암전 없이 넘어갑니다.");
            yield break;
        }

        yield return PlayDefaultState();
        Debug.Log("[암전] 애니메이션 끝");

        if (!withCrow)
        {
            Debug.Log("[암전] 획득액이 없어 까마귀 없이 넘어감");
            yield break;
        }

        CrowFlyby crow = SpawnCrow();
        while (crow != null && !crow.IsDone) yield return null;
        Debug.Log("[암전] 까마귀 지나감");
    }

    //검은 화면을 seconds초 동안 서서히 걷어 내고 끈다. (조난 구조 후 지상에서 눈을 뜰 때)
    //Animator는 마지막 장면 그대로 멈춰 두고, CanvasGroup 투명도로 밝힌다. 다음 FadeOut은 다시 처음부터 재생한다.
    public IEnumerator FadeIn(float seconds = 0.5f)
    {
        if (!fadeGroup.gameObject.activeSelf) yield break;
        if (animator != null) animator.enabled = false; //애니메이션이 투명도를 다시 덮어쓰지 않게

        float start = Time.realtimeSinceStartup;
        while (seconds > 0f && Time.realtimeSinceStartup - start < seconds)
        {
            fadeGroup.alpha = 1f - (Time.realtimeSinceStartup - start) / seconds;
            yield return null;
        }

        fadeGroup.alpha = 1f;
        fadeGroup.blocksRaycasts = false;
        fadeGroup.gameObject.SetActive(false);
        Debug.Log("[암전] 화면 밝아짐");
    }

    //Animator를 처음 상태(기본 상태, 0초)로 되돌려 재생하고, 클립 길이만큼 실제 시간으로 기다린다.
    //(상태 정보로 끝을 판정하면 켜진 직후 프레임에 값이 맞지 않아 일찍 끝나는 경우가 있어 시간으로 기다린다)
    //클립의 Loop Time이 켜져 있어도 한 바퀴 길이만 기다린다. (반복 화면이 보이지 않게 꺼 두는 것을 권장)
    IEnumerator PlayDefaultState()
    {
        animator.gameObject.SetActive(true);
        animator.enabled = true; //FadeIn에서 꺼 둔 경우 다시 켠다
        animator.Rebind();     //기본 상태 0초부터 다시 시작 (켜지면서 이미 재생된 부분 무시)
        animator.Update(0f);   //이번 프레임에 바로 반영

        float duration = GetClipLength();
        float start = Time.realtimeSinceStartup;
        yield return new WaitForSecondsRealtime(duration); //Animator도 UnscaledTime으로 돌므로 실제 시간과 맞는다
        Debug.Log($"[암전] 애니메이션 재생 {Time.realtimeSinceStartup - start:F2}초 (클립 {duration:F2}초)");
    }

    //암전 컨트롤러의 클립 길이(여러 개면 가장 긴 것)를 Animator 속도로 나눈 값. 클립이 없으면 0
    float GetClipLength()
    {
        RuntimeAnimatorController controller = animator.runtimeAnimatorController;
        if (controller == null)
        {
            Debug.LogWarning("[암전] Animator에 컨트롤러가 없습니다.");
            return 0f;
        }

        float length = 0f;
        foreach (AnimationClip clip in controller.animationClips)
        {
            if (clip != null) length = Mathf.Max(length, clip.length);
        }
        float speed = animator.speed > 0f ? animator.speed : 1f;
        return length / speed;
    }

    //까마귀 프리팹이나 메인 카메라가 없으면 null (까마귀 없이 암전만 한다)
    CrowFlyby SpawnCrow()
    {
        if (crowPrefab == null) return null;
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[암전] 메인 카메라가 없어 까마귀 연출을 건너뜁니다.");
            return null;
        }

        //암전 이미지의 자식으로 넣어 검은 화면 위에 그린다
        CrowFlyby crow = Instantiate(crowPrefab);
        crow.Fly((RectTransform)fadeGroup.transform, cam);
        OnCrowSpawned?.Invoke();
        return crow;
    }
}
