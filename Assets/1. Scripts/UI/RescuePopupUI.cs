using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//조난 구조 청구서 팝업 ("긴급탈출 서비스 청구서"). 지하에서 랜턴이 꺼지면 암전 위에 띄운다.
//맨 위 칸(costSlot, 씬에 미리 배치)에 구출비용을, 그 아래에 사라진 광물(종류당 SettlementSlotUI 한 칸)을 보여 주고,
//넘어가기 버튼이 눌릴 때까지 기다린다. 그 뒤 GameManager가 플레이어를 지상(RescueSpot)으로 옮긴다.
//GameManager가 찾아서 쓴다. 씬에 없거나 연결이 빠져 있으면 팝업 없이 바로 지상으로 옮긴다.
public class RescuePopupUI : MonoBehaviour
{
    [Header("화면")]
    [SerializeField] GameObject panel;        //팝업 전체 (뒷 배경 포함, 예: Popup on Rescue Back). 시작 시 끈다
    [SerializeField] Button nextButton;       //넘어가기 버튼 (평소엔 꺼 둠. 팝업이 열릴 때 켠다)

    [Header("목록")]
    [SerializeField] SettlementSlotUI costSlot;    //씬에 미리 배치한 구출비용 칸 (Content 안에 두면 맨 위에 고정)
    [SerializeField] Sprite goldIcon;              //구출비용 칸 아이콘 (정산 화면의 총 골드 아이콘과 같은 것). 비워 두면 씬에 놓아 둔 아이콘을 그대로 쓴다
    [SerializeField] SettlementSlotUI slotPrefab;  //사라진 광물 한 칸 프리팹 (정산 화면과 같은 슬롯 프리팹을 써도 된다)
    [SerializeField] Transform content;            //Scroll View의 Content
    [SerializeField] ScrollRect scrollRect;        //선택: 열 때 스크롤을 맨 위로 되돌린다

    [Header("문구")]
    [SerializeField] string costName = "긴급탈출 서비스 청구서"; //구출비용 칸 이름
    [SerializeField] string costFormat = "- {0}G";               //구출비용 칸 금액. {0} 자리에 구출비용
    [SerializeField] string lostFormat = "- {0}";                //사라진 광물 수량. {0} 자리에 사라진 개수

    bool confirmed;

    //panel/넘어가기 버튼이 없으면 기다릴 방법이 없다
    public bool IsReady => panel != null && nextButton != null;

    void Awake()
    {
        //씬에 견본으로 놓아 둔 칸이 보이지 않도록 미리 비우고 팝업을 닫아 둔다
        ClearSlots();
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        if (panel != null) panel.SetActive(false);
    }

    //팝업을 띄우고 넘어가기 버튼이 눌릴 때까지 기다린다. 닫는 것은 Hide (GameManager가 지상으로 옮긴 뒤 부른다).
    //(GameManager의 코루틴에서 yield return으로 사용)
    public IEnumerator Show(int rescueCost, List<SettlementLine> lostMinerals)
    {
        BuildSlots(rescueCost, lostMinerals);
        panel.SetActive(true);

        if (scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 1f;
        }
        Debug.Log($"[조난] 구조 청구서 표시: 구출비용 {rescueCost}G, 사라진 광물 {lostMinerals.Count}종");

        confirmed = false;
        nextButton.gameObject.SetActive(true);
        nextButton.interactable = true;
        nextButton.onClick.AddListener(OnNext);

        while (!confirmed) yield return null;

        nextButton.onClick.RemoveListener(OnNext);
        nextButton.gameObject.SetActive(false);
    }

    public void Hide()
    {
        if (panel != null) panel.SetActive(false);
    }

    void BuildSlots(int rescueCost, List<SettlementLine> lostMinerals)
    {
        ClearSlots();

        if (costSlot != null && !costSlot.gameObject.scene.IsValid())
            Debug.LogWarning("[조난] costSlot에 프리팹 에셋이 연결되어 있습니다. 씬(Hierarchy)에 있는 구출비용 칸을 연결하세요.");
        else if (costSlot != null)
        {
            costSlot.SetTexts(costName, string.Format(costFormat, rescueCost));
            if (goldIcon != null) costSlot.SetIcon(goldIcon);
            if (costSlot.transform.parent == content) costSlot.transform.SetAsFirstSibling();
        }
        else Debug.LogWarning("[조난] costSlot이 연결되지 않아 구출비용 칸을 표시하지 않습니다.");

        if (slotPrefab == null || content == null)
        {
            Debug.LogWarning("[조난] 슬롯 프리팹 또는 Content가 연결되지 않아 사라진 광물 목록을 표시하지 않습니다.");
            return;
        }

        foreach (SettlementLine line in lostMinerals)
        {
            SettlementSlotUI slot = Instantiate(slotPrefab, content);
            slot.SetupLost(line, lostFormat);
        }
    }

    //이전에 만든 칸(그리고 Content 안에 놓아 둔 견본 칸)을 지운다. 구출비용 칸은 남긴다.
    void ClearSlots()
    {
        if (content == null) return;
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Transform child = content.GetChild(i);
            if (costSlot != null && child == costSlot.transform) continue;
            Destroy(child.gameObject);
        }
    }

    void OnNext() { confirmed = true; }
}
