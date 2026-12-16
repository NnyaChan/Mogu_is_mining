using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//핸드폰 인터넷 상점 화면 (05_Economy.md). 정산 다음에 열린다.
//맨 위에 보유 골드, 그 아래 품목 목록(품목 한 줄 = ShopSlotUI 프리팹), 넘어가기 버튼.
//품목은 ItemCatalog.shopItems를 순서대로 보여준다. 곡괭이·클로는 다음에 살 수 있는 단계 한 줄만 보인다.
//엔딩 아이템을 사면 그 자리에서 엔딩 컷신(EndingCutscene)을 재생하고, 끝나면(암전까지) 넘어가기를 누른 것처럼 다음 날로 넘어간다.
//이때는 "저장 중"을 띄우지 않는다 (컷신 마지막 장면·암전 화면을 그대로 둔 채 저장 → 재로드).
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
    bool endingRequested; //엔딩 아이템을 샀음 → Show가 컷신을 재생한다

    //물건을 하나 샀을 때 (산 품목 ID). ItemCountUI가 구독해서 개수 표시를 갱신한다.
    public event Action<string> OnPurchased;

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
        endingRequested = false;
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

        while (!confirmed)
        {
            if (endingRequested)
            {
                //컷신 중에는 상점을 누르지 못하게 막고, 끝나면 넘어가기와 같이 저장 → 다음 날
                nextButton.interactable = false;
                foreach (ShopSlotUI slot in slots) slot.SetBuyable(false);
                yield return PlayEnding();
                confirmed = true;
                break;
            }
            yield return null;
        }

        nextButton.onClick.RemoveListener(OnNext);
        nextButton.interactable = false; //저장하는 동안 다시 누르지 못하게 (화면은 Hide 때 닫힌다)
        foreach (ShopSlotUI slot in slots) slot.SetBuyable(false);
    }

    //구매 버튼 (ShopSlotUI가 호출)
    public void Buy(ShopSlotUI slot)
    {
        if (data == null || confirmed || endingRequested) return;
        if (!Shop.TryBuy(data, slot.Entry)) return;
        Refresh();
        OnPurchased?.Invoke(slot.Entry.id);
        if (ItemTable.IsEndingItem(slot.Entry.id)) endingRequested = true;
    }

    public IEnumerator ShowSaving()
    {
        if (savingText == null || endingRequested) yield break; //엔딩 뒤에는 "저장 중" 없이 저장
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
            //곡괭이·클로는 다음 단계 한 줄만 보인다 (최종 단계까지 샀으면 그 줄은 사라진다). 엔딩 아이템은 산 뒤로 사라진다
            slot.gameObject.SetActive(state != ShopState.NotNextLevel && state != ShopState.SoldOut);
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

    //엔딩 컷신 재생. 씬에 없으면 건너뛴다 (구매·저장은 그대로 된다)
    IEnumerator PlayEnding()
    {
        EndingCutscene cutscene = FindAnyObjectByType<EndingCutscene>(FindObjectsInactive.Include);
        if (cutscene == null)
        {
            Debug.LogError("[엔딩] 씬에 EndingCutscene이 없어 컷신을 건너뜁니다.");
            yield break;
        }
        yield return cutscene.Play();
    }
}
