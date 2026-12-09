using TMPro;
using UnityEngine;
using UnityEngine.UI;

//시세 이벤트 창. 지상의 이벤트 표지판(EventSign)을 상호작용하면 열린다.
//  이벤트 그림(eventImage) + 하단 문구(captionText) + 이벤트 결과(resultText) + 닫기 버튼
//열려 있는 동안 게임이 멈춘다 (GameManager.SetPaused). 닫기 버튼으로만 닫는다.
//(Canvas 아래 켜져 있는 오브젝트에 붙이고, 창 패널은 평소에 꺼 둔다)
public class MarketEventUI : MonoBehaviour
{
    [SerializeField] GameObject panel;      //창 전체 (뒷 배경 포함, 평소엔 꺼 둠)
    [SerializeField] Image eventImage;      //이벤트 내용 그림
    [SerializeField] TMP_Text captionText;  //하단 문구 (예: "금의 가격이 하락합니다")
    [SerializeField] TMP_Text resultText;   //이벤트 결과 (예: "10G->6G")
    [SerializeField] Button closeButton;    //닫기

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (panel == null) Debug.LogError("[시세] 시세 이벤트 창 panel이 연결되지 않았습니다. 창을 열 수 없습니다.");
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        else Debug.LogWarning("[시세] 닫기 버튼이 연결되지 않았습니다. 창을 닫을 수 없습니다.");

        if (panel != null) panel.SetActive(false);
    }

    //창이 열린 채로 이 오브젝트가 사라져도(씬 전환) 시간이 멈춘 채 남지 않게
    void OnDestroy()
    {
        if (IsOpen && GameManager.Instance != null) GameManager.Instance.SetPaused(false);
    }

    //창을 연다. 비워 둔(null) 항목은 씬에 배치된 그림·문구를 그대로 쓴다.
    public void Open(Sprite image = null, string caption = null, string result = null)
    {
        if (panel == null || IsOpen) return;
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return; //정산·암전 중이나 다른 창(설정)으로 멈춘 중에는 열지 않는다
        if (SaveFailPopup.IsAnyOpen) return;

        if (image != null && eventImage != null) eventImage.sprite = image;
        if (caption != null && captionText != null) captionText.text = caption;
        if (result != null && resultText != null) resultText.text = result;

        panel.SetActive(true);
        gm.SetPaused(true);
        Debug.Log("[시세] 시세 이벤트 창 열림");
    }

    public void Close()
    {
        if (!IsOpen) return;
        panel.SetActive(false);
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
        Debug.Log("[시세] 시세 이벤트 창 닫힘");
    }
}
