using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//핸드폰 인터넷 상점 화면 (05_Economy.md). 정산 다음에 열린다.
//맨 위에 보유 골드, 그 아래 품목 목록(품목 한 줄 = ShopSlotUI 프리팹), 넘어가기 버튼.
//품목은 ItemCatalog.shopItems를 순서대로 보여준다. 곡괭이·클로는 다음에 살 수 있는 단계 한 줄만 보인다.
//GameManager가 일차 종료 때 찾아서 쓴다. 씬에 없거나 연결이 빠져 있으면 상점은 건너뛴다.
public class ShopUI : MonoBehaviour, ISavingIndicator
{
    [SerializeField] GameObject panel;               //상점 화면 전체 (평소엔 꺼 둠)
    [SerializeField] TMP_Text moneyText;             //보유 골드
    [SerializeField] string moneyFormat = "보유 골드 {0}G"; //{0} 자리에 소지금
    [SerializeField] ShopSlotUI slotPrefab;          //품목 한 줄 프리팹
    [SerializeField] Transform content;              //Scroll View의 Content (Vertical Layout Group 권장)
    [SerializeField] Button nextButton;              //넘어가기 버튼
    [SerializeField] ScrollRect scrollRect;          //선택: 열 때 스크롤을 맨 위로 되돌린다
    [SerializeField] GameObject savingText;          //선택: "저장 중" 표시 (평소엔 꺼 둠)
    [SerializeField] float savingMinSeconds = 0.5f;  //저장이 순식간에 끝나도 "저장 중"을 이 시간만큼은 보여준다

    readonly List<ShopSlotUI> slots = new List<ShopSlotUI>();
    PlayerData data;
    bool confirmed;

    //상점을 띄울 수 있는가. 아니면 GameManager가 상점을 건너뛴다 (넘어가기를 기다릴 방법이 없으므로)
    public bool IsReady => panel != null && nextButton != null && slotPrefab != null && content != null;

    void Awake()
    {
        //씬에 견본으로 놓아 둔 칸이 첫 프레임에 보이지 않도록 미리 비운다
        ClearSlots();
        HideSaving();
    }

    //상점을 열고 넘어가기 버튼이 눌릴 때까지 기다린다. (GameManager의 코루틴에서 yield return으로 사용)
    public IEnumerator Show(PlayerData data, ItemCatalog catalog)
    {
        if (!IsReady)
        {
            Debug.LogError("[상점] ShopUI의 panel / nextButton / slotPrefab / content 중 연결되지 않은 것이 있어 상점을 건너뜁니다.");
            yield break;
        }

        this.data = data;
        BuildSlots(catalog);
        Refresh();

        confirmed = false;
        HideSaving();
        nextButton.interactable = true;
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
        nextButton.interactable = false; //저장하는 동안 다시 누르지 못하게 (화면은 Hide 때 닫힌다)
        foreach (ShopSlotUI slot in slots) slot.SetBuyable(false);
    }

    //구매 버튼 (ShopSlotUI가 호출)
    public void Buy(ShopSlotUI slot)
    {
        if (data == null || confirmed) return;
        if (Shop.TryBuy(data, slot.Entry)) Refresh();
    }

    public IEnumerator ShowSaving()
    {
        if (savingText == null) yield break;
        savingText.SetActive(true);
        yield return new WaitForSecondsRealtime(savingMinSeconds);
    }

    public void HideSaving()
    {
        if (savingText != null) savingText.SetActive(false);
    }

    //상점 화면을 닫는다. 일차 종료 때는 부르지 않는다 (씬 재로드로 사라지며, 먼저 닫으면 재로드 전 한 프레임 뒤 패널이 비친다)
    public void Hide()
    {
        HideSaving();
        if (panel != null) panel.SetActive(false);
    }

    void BuildSlots(ItemCatalog catalog)
    {
        ClearSlots();
        if (catalog == null || catalog.shopItems == null)
        {
            Debug.LogWarning("[상점] ItemCatalog의 상점 품목이 없어 빈 상점을 엽니다.");
            return;
        }

        foreach (ShopEntry entry in catalog.shopItems)
        {
            if (entry == null || !ItemTable.IsKnown(entry.id)) continue; //알 수 없는 ID는 ItemCatalog.OnValidate가 경고한다
            ShopSlotUI slot = Instantiate(slotPrefab, content);
            slot.Setup(this, entry);
            if (AudioManager.Instance != null) AudioManager.Instance.RegisterButtons(slot.gameObject); //실행 중에 만든 구매 버튼에도 클릭 소리
            slots.Add(slot);
        }
        Debug.Log($"[상점] 품목 {slots.Count}개");
    }

    //보유 골드와 각 줄의 표시·구매 버튼을 지금 상태로 맞춘다. (열 때, 살 때마다)
    void Refresh()
    {
        if (moneyText != null) moneyText.text = string.Format(moneyFormat, data.money);

        foreach (ShopSlotUI slot in slots)
        {
            ShopState state = Shop.GetState(data, slot.Entry);
            //곡괭이·클로는 다음 단계 한 줄만 보인다 (최종 단계까지 샀으면 그 줄은 사라진다)
            slot.gameObject.SetActive(state != ShopState.NotNextLevel);
            slot.SetBuyable(state == ShopState.Buyable);
        }
    }

    //이전에 만든 칸(그리고 Content 안에 놓아 둔 견본 칸)을 지운다
    void ClearSlots()
    {
        slots.Clear();
        if (content == null) return;
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Destroy(content.GetChild(i).gameObject);
        }
    }

    void OnNext() { confirmed = true; }
}
