using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

//핸드폰 정산 화면. 흐름:
//  패널 켜기 → "정산 중" 문구(settlingObject)를 settlingSeconds초 보여 준 뒤 끄기
//    (지하 상단에서 랜턴이 꺼져 귀환한 날은 같은 TMP(settlingText)에 escapedSettlingText를 넣어 보여 준다)
//  → 오늘 획득 금액이 있으면 정산 화면(resultScreen), 없으면 빈 화면(emptyScreen)을 켜기
//  → 넘어가기 버튼을 누르면 켰던 오브젝트를 모두 끄고 다음(상점 → 저장 → 암전 → 까마귀)으로 넘어간다.
//  패널은 끄지 않고 남겨 두어 암전·까마귀가 패널 위로 지나간다. 다음 일차는 씬 재로드로 패널이 꺼진 채 시작한다.
//정산 화면은 오늘 획득한 광물을 스크롤 목록(광물 한 종류 = SettlementSlotUI 한 칸)으로 보여주고,
//오늘 번 총 골드는 씬에 미리 배치한 칸(totalSlot)에 표시한다 (Content 안에 있으면 맨 위로 고정).
//GameManager가 일차 종료 때 찾아서 쓴다. 씬에 없거나 연결이 빠져 있으면 정산은 화면 없이 처리된다.
public class SettlementUI : MonoBehaviour
{
    [Header("화면")]
    [SerializeField] GameObject panel;                 //정산 화면 전체 (평소엔 꺼 둠)
    [SerializeField] GameObject settlingObject;        //선택: "정산 중" 문구 (평소엔 꺼 둠)
    [SerializeField] float settlingSeconds = 2f;       //"정산 중" 문구를 보여 주는 시간
    [SerializeField] TMP_Text settlingText;            //선택: settlingObject 아래의 문구 TMP. 지하 상단에서 랜턴이 꺼져 귀환한 날은 문구를 바꾼다
    [SerializeField] string escapedSettlingText = "휴, 겨우 빠져나왔다!"; //지하 상단 귀환 때 settlingText에 넣을 문구
    [SerializeField] GameObject resultScreen;          //선택: 획득 금액이 있을 때 켜는 정산 화면 (광물 목록, 합계)
    [SerializeField] GameObject emptyScreen;           //선택: 획득 금액이 없을 때 켜는 화면

    [Header("넘어가기")]
    [FormerlySerializedAs("confirmButton")]
    //버튼은 평소에 꺼 둔다. 화면이 켜질 때 기다릴 버튼 하나만 켜고, 넘어가기 후 다시 끈다.
    [SerializeField] Button nextButton;                //넘어가기 버튼 (정산 화면용. 빈 화면용 버튼이 따로 없으면 둘 다 이 버튼)
    [SerializeField] Button emptyNextButton;           //선택: 빈 화면 안에 따로 둔 넘어가기 버튼

    [Header("목록")]
    [SerializeField] SettlementSlotUI slotPrefab;      //광물 한 칸 프리팹
    [FormerlySerializedAs("totalSlotPrefab")]
    [SerializeField] SettlementSlotUI totalSlot;       //선택: 씬에 미리 배치한 총 골드 칸 (Content 안에 두면 맨 위에 고정)
    [SerializeField] Sprite goldIcon;                  //선택: 총 골드 칸 아이콘
    [SerializeField] Transform content;                //Scroll View의 Content (Vertical/Grid Layout Group 권장)
    [SerializeField] TMP_Text totalText;               //선택: 이번 일차 획득 골드
    [SerializeField] string totalTextFormat = "{0}G";  //totalText 문구. {0} 자리에 이번 일차 획득 골드
    [SerializeField] ScrollRect scrollRect;            //선택: 열 때 스크롤을 맨 위로 되돌린다

    bool confirmed;
    string defaultSettlingText; //인스펙터에서 입력해 둔 평소 문구 ("기다려봐!! 정산중....")

    void Awake()
    {
        if (settlingText != null) defaultSettlingText = settlingText.text;
        //씬에 견본으로 놓아 둔 칸이 첫 프레임에 보이지 않도록 미리 비운다
        ClearSlots();
        HideAll();
    }

    //"정산 중" → 정산 화면/빈 화면 → 넘어가기 버튼이 눌릴 때까지 기다린 뒤 화면을 닫는다.
    //(GameManager의 코루틴에서 yield return으로 사용)
    //escapedNearSurface: 지하 상단(귀환 가능 구역)에서 랜턴이 꺼져 귀환 처리된 날. "정산 중" 문구 대신 escapedSettlingText를 보여 준다.
    public IEnumerator Show(SettlementReport report, int moneyBefore, bool escapedNearSurface = false)
    {
        //panel/넘어가기 버튼이 없으면 기다릴 방법이 없어 일차 종료가 멈추므로, 화면 없이 넘어간다.
        if (panel == null || nextButton == null)
        {
            Debug.LogError("[정산] SettlementUI의 panel 또는 nextButton이 연결되지 않아 정산 화면을 건너뜁니다.");
            yield break;
        }

        bool hasEarnings = report.Total > 0;
        BuildSlots(report);
        if (totalText != null) totalText.text = string.Format(totalTextFormat, report.Total);

        HideAll();
        panel.SetActive(true);

        //"정산 중" 문구
        if (settlingObject != null)
        {
            if (settlingText != null)
            {
                if (defaultSettlingText == null) defaultSettlingText = settlingText.text; //Awake 전에 불린 경우 대비
                settlingText.text = escapedNearSurface ? escapedSettlingText : defaultSettlingText;
            }
            else if (escapedNearSurface) Debug.LogWarning("[정산] settlingText가 연결되지 않아 귀환 문구를 표시하지 못합니다.");
            settlingObject.SetActive(true);
            yield return new WaitForSecondsRealtime(settlingSeconds);
            settlingObject.SetActive(false);
        }

        //조건에 맞는 화면 하나만 켠다
        GameObject screen = hasEarnings ? resultScreen : emptyScreen;
        if (screen != null) screen.SetActive(true);
        else Debug.LogWarning($"[정산] {(hasEarnings ? "resultScreen" : "emptyScreen")}이 연결되지 않았습니다.");
        Debug.Log($"[정산] {(hasEarnings ? $"정산 화면 (획득 {report.Total}G)" : "획득 금액 없음 화면")}");

        //레이아웃이 계산된 뒤에 스크롤 위치를 맞춘다
        if (hasEarnings && scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 1f;
        }

        //빈 화면에 넘어가기 버튼이 따로 있으면 그 버튼을 기다린다
        Button button = (!hasEarnings && emptyNextButton != null) ? emptyNextButton : nextButton;
        confirmed = false;
        button.gameObject.SetActive(true); //버튼은 평소에 꺼 두므로 여기서 켠다 (넘어가기 후 HideAll에서 다시 끔)
        button.interactable = true;
        button.onClick.AddListener(OnNext);

        while (!confirmed) yield return null;

        button.onClick.RemoveListener(OnNext);
        HideAll(); //패널은 켜 둔 채 암전·까마귀까지 보이게 한다 (씬 재로드로 사라진다)
    }

    //패널 안에서 켰던 오브젝트(문구, 화면, 버튼)를 모두 끈다. 패널 자체는 건드리지 않는다.
    void HideAll()
    {
        if (settlingObject != null) settlingObject.SetActive(false);
        if (resultScreen != null) resultScreen.SetActive(false);
        if (emptyScreen != null) emptyScreen.SetActive(false);
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        if (emptyNextButton != null) emptyNextButton.gameObject.SetActive(false);
    }

    void BuildSlots(SettlementReport report)
    {
        ClearSlots();

        //총 골드 칸: 씬에 놓아 둔 오브젝트의 내용만 갱신한다
        if (totalSlot != null && !totalSlot.gameObject.scene.IsValid())
        {
            //프리팹 에셋이 연결되어 있으면 화면의 칸이 아니라 에셋이 바뀐다
            Debug.LogWarning("[정산] totalSlot에 프리팹 에셋이 연결되어 있습니다. 씬(Hierarchy)에 있는 총 골드 칸을 연결하세요.");
        }
        else if (totalSlot != null)
        {
            totalSlot.SetupTotal(report.Total, goldIcon);
            if (totalSlot.transform.parent == content) totalSlot.transform.SetAsFirstSibling();
        }
        else Debug.LogWarning("[정산] totalSlot이 연결되지 않아 총 골드 칸을 표시하지 않습니다.");

        if (slotPrefab == null || content == null)
        {
            Debug.LogWarning("[정산] 슬롯 프리팹 또는 Content가 연결되지 않아 광물 목록을 표시하지 않습니다.");
            return;
        }

        foreach (SettlementLine line in report.lines)
        {
            SettlementSlotUI slot = Instantiate(slotPrefab, content);
            slot.Setup(line);
        }
        Debug.Log($"[정산] 목록 표시: 총 골드 {report.Total}G + 광물 {report.lines.Count}종");
    }

    //이전에 만든 칸(그리고 Content 안에 놓아 둔 견본 칸)을 지운다. 총 골드 칸은 남긴다.
    void ClearSlots()
    {
        if (content == null) return;
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Transform child = content.GetChild(i);
            if (totalSlot != null && child == totalSlot.transform) continue;
            Destroy(child.gameObject);
        }
    }

    void OnNext() { confirmed = true; }
}
