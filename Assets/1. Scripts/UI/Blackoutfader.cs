using System;
using System.Collections;
using UnityEngine;

//화면 암전 연출. 이 스크립트는 '항상 켜져 있는' 오브젝트(예: Canvas)에 붙이고,
//검은 Image의 CanvasGroup(비활성 상태여도 됨)을 fadeGroup에, 암전 애니메이션 Animator를 animator에 연결한다.
//하루 종료 시 animator의 기본 상태(Entry에 연결된 상태)를 처음부터 끝까지 재생한 뒤 까마귀를 날리고,
//까마귀가 다 지나가면 끝난다. 새 일차는 씬 재로드로 바로 밝은 화면에서 시작한다.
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
    public IEnumerator FadeOut()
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

        CrowFlyby crow = SpawnCrow();
        while (crow != null && !crow.IsDone) yield return null;
        Debug.Log("[암전] 까마귀 지나감");
    }

    //Animator를 처음 상태(기본 상태, 0초)로 되돌려 재생하고 한 바퀴 끝날 때까지 기다린다.
    //클립의 Loop Time이 켜져 있어도 첫 바퀴가 끝나면 넘어간다. (반복 화면이 보이지 않게 꺼 두는 것을 권장)
    IEnumerator PlayDefaultState()
    {
        animator.gameObject.SetActive(true);
        animator.Rebind();     //기본 상태 0초부터 다시 시작 (켜지면서 이미 재생된 부분 무시)
        animator.Update(0f);   //이번 프레임에 바로 반영

        int stateHash = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        while (true)
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.fullPathHash != stateHash) break;  //다른 상태로 넘어감 (기본 상태가 끝났다)
            if (info.normalizedTime >= 1f) break;       //한 바퀴 다 재생됨
            yield return null;
        }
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
