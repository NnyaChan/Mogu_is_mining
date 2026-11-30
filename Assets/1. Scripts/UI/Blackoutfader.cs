using System.Collections;
using UnityEngine;

//화면 암전 연출. 이 스크립트는 '항상 켜져 있는' 오브젝트(예: Canvas)에 붙이고,
//검은 Image의 CanvasGroup(비활성 상태여도 됨)을 fadeGroup에 연결한다.
public class BlackoutFader : MonoBehaviour
{
    [SerializeField] CanvasGroup fadeGroup;   //암전용 검은 Image의 CanvasGroup
    [SerializeField] float fadeInTime = 1f; //새 일차 시작 시 밝아지는 시간
    [SerializeField] CrowFlyby crowPrefab;    //선택: 암전 때 화면을 가로지르는 까마귀 (Crow 프리팹)

    void Awake()
    {
        fadeGroup.alpha = 0f;
        fadeGroup.gameObject.SetActive(false);
    }

    void Start()
    {
        //2일차부터는 검은 화면에서 시작해 서서히 밝아진다.
        if (GameManager.Instance != null && GameManager.Instance.Day > 1)
        {
            StartCoroutine(FadeIn());
        }
    }

    //완전히 암전된 뒤 까마귀를 날려 보내고, 까마귀가 화면 밖으로 나갈 때까지 기다린다.
    public IEnumerator FadeOut(float duration)
    {
        fadeGroup.gameObject.SetActive(true);
        fadeGroup.blocksRaycasts = true; //암전 중 마우스 클릭이 아래로 새지 않게
        yield return Fade(0f, 1f, duration);
        CrowFlyby crow = SpawnCrow();
        while (crow != null && !crow.IsDone) yield return null;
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
        return crow;
    }

    IEnumerator FadeIn()
    {
        fadeGroup.gameObject.SetActive(true);
        fadeGroup.alpha = 1f;
        yield return Fade(1f, 0f, fadeInTime);
        fadeGroup.gameObject.SetActive(false); //다 밝아지면 다시 끔
    }

    //timeScale과 무관하게 동작하도록 unscaledDeltaTime 사용.
    //씬 로드 직후(맵 생성 등) 한 프레임이 길게 걸리면 그 시간이 통째로 더해져 페이드가 순식간에 끝나므로,
    //한 프레임에 더하는 시간을 0.05초로 제한한다.
    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            fadeGroup.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        fadeGroup.alpha = to;
    }
}