using System.Collections;
using UnityEngine;
using UnityEngine.UI;

//데이터 저장 실패 안내 팝업. (뒷 배경 + 안내 TMP + 다시 시도 버튼, 안내 문구는 씬의 TMP에 직접 적는다)
//GameManager가 일차 종료 저장에 실패하면 찾아서 띄우고, 다시 시도 버튼이 눌릴 때까지 기다린다.
//저장에 성공할 때까지 반복하므로 '돌아가기'는 없다.
//StartScene에서는 TitleMenu가 새로하기 슬롯 생성에 실패했을 때 같은 방식으로 쓴다.
public class SaveFailPopup : MonoBehaviour
{
    //팝업이 하나라도 떠 있는가 (IdleReturnToTitle이 이 동안 방치 타이머를 멈춘다)
    public static bool IsAnyOpen { get; private set; }

    [SerializeField] GameObject panel;  //팝업 전체 (뒷 배경 포함, 평소엔 꺼 둠)
    [SerializeField] Button retryButton; //다시 시도 버튼

    bool retry;

    //panel/버튼이 연결되지 않았으면 기다릴 방법이 없다
    public bool IsReady => panel != null && retryButton != null;

    //팝업을 띄우고 다시 시도 버튼이 눌릴 때까지 기다린다. (GameManager의 코루틴에서 yield return으로 사용)
    public IEnumerator WaitForRetry()
    {
        retry = false;
        retryButton.onClick.AddListener(OnRetry);
        panel.SetActive(true);
        IsAnyOpen = true;

        while (!retry) yield return null;

        IsAnyOpen = false;
        retryButton.onClick.RemoveListener(OnRetry);
        panel.SetActive(false);
    }

    //팝업이 떠 있는 채로 씬이 바뀌어도 열림 상태가 남지 않게
    void OnDestroy()
    {
        IsAnyOpen = false;
    }

    void OnRetry() { retry = true; }
}
