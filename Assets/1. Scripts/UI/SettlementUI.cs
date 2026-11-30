using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

//핸드폰 정산 화면. 오늘 획득한 광물을 스크롤 목록(광물 한 종류 = SettlementSlotUI 한 칸)으로 보여주고,
//넘어가기 버튼을 누를 때까지 기다린다.
//GameManager가 일차 종료 때 찾아서 쓴다. 씬에 없거나 연결이 빠져 있으면 정산은 화면 없이 처리된다.
public class SettlementUI : MonoBehaviour
{
    [SerializeField] GameObject panel;                 //정산 화면 전체 (평소엔 꺼 둠)
    [SerializeField] SettlementSlotUI slotPrefab;      //광물 한 칸 프리팹
    [SerializeField] Transform content;                //Scroll View의 Content (Vertical/Grid Layout Group 권장)
    [SerializeField] GameObject emptyMessage;          //선택: 오늘 캔 광물이 없을 때 보여줄 오브젝트
    [SerializeField] TMP_Text totalText;               //선택: 합계 / 소지금
    [FormerlySerializedAs("confirmButton")]
    [SerializeField] Button nextButton;                //넘어가기 버튼
    [SerializeField] ScrollRect scrollRect;            //선택: 열 때 스크롤을 맨 위로 되돌린다

    bool confirmed;

    void Awake()
    {
        //씬에 견본으로 놓아 둔 칸이 첫 프레임에 보이지 않도록 미리 비운다
        ClearSlots();
    }

    //정산 내역을 보여주고 넘어가기 버튼이 눌릴 때까지 기다린다. (GameManager의 코루틴에서 yield return으로 사용)
    public IEnumerator Show(SettlementReport report, int moneyBefore)
    {
        //panel/넘어가기 버튼이 없으면 기다릴 방법이 없어 일차 종료가 멈추므로, 화면 없이 넘어간다.
        if (panel == null || nextButton == null)
        {
            Debug.LogError("[정산] SettlementUI의 panel 또는 nextButton이 연결되지 않아 정산 화면을 건너뜁니다.");
            yield break;
        }

        BuildSlots(report);
        if (totalText != null)
        {
            string text = $"합계 {report.Total}G";
            if (report.rescueCost > 0) text += $"\n구출비용 -{report.rescueCost}G";
            totalText.text = text + $"\n소지금 {moneyBefore}G → {moneyBefore + report.NetChange}G";
        }

        confirmed = false;
        nextButton.onClick.AddListener(OnNext);
        panel.SetActive(true);

        //레이아웃이 계산된 뒤에 스크롤 위치를 맞춘다
        if (scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 1f;
        }

        while (!confirmed) yield return null;

        nextButton.onClick.RemoveListener(OnNext);
        panel.SetActive(false);
    }

    void BuildSlots(SettlementReport report)
    {
        ClearSlots();

        if (slotPrefab == null || content == null)
        {
            Debug.LogWarning("[정산] 슬롯 프리팹 또는 Content가 연결되지 않아 광물 목록을 표시하지 않습니다.");
        }
        else
        {
            foreach (SettlementLine line in report.lines)
            {
                SettlementSlotUI slot = Instantiate(slotPrefab, content);
                slot.Setup(line);
            }
        }

        if (emptyMessage != null) emptyMessage.SetActive(report.lines.Count == 0);
        Debug.Log($"[정산] 목록 표시: {report.lines.Count}종");
    }

    //이전에 만든 칸(그리고 Content 안에 놓아 둔 견본 칸)을 지운다
    void ClearSlots()
    {
        if (content == null) return;
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Destroy(content.GetChild(i).gameObject);
        }
    }

    void OnNext() { confirmed = true; }
}
