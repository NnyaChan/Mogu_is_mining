using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//불러오기 화면("어떤 파일을 여시겠습니까?"). 저장된 슬롯을 스크롤 목록으로 보여준다. (Save tab 프리팹 루트에 붙인다)
//열 때마다 세이브 폴더를 다시 읽어 슬롯 칸(SaveSlotUI 프리팹)을 새로 만든다.
//삭제 버튼을 누르면 삭제 모드가 되고, 이때 슬롯을 누르면 게임을 시작하는 대신 삭제 확인 창(SaveDeletePopup)이 뜬다.
public class SaveSlotList : MonoBehaviour
{
    [SerializeField] GameObject panel;        //목록 창 전체. 비워두면 이 오브젝트를 켜고 끈다
    [SerializeField] SaveSlotUI slotPrefab;   //슬롯 한 칸 프리팹 (Save 프리팹)
    [SerializeField] Transform content;       //Scroll View의 Content (Vertical Layout Group 권장)
    [SerializeField] GameObject emptyMessage; //선택: 세이브가 하나도 없을 때 보여줄 오브젝트

    [Header("삭제")]
    [SerializeField] Button deleteModeButton;      //삭제 모드 켜기/끄기 버튼
    [SerializeField] SaveDeletePopup deletePopup;  //삭제 확인 창
    [SerializeField] TMP_Text titleText;           //선택: 목록 위 안내 문구. 삭제 모드에 따라 아래 두 문구로 바뀐다
    [SerializeField] string openTitle = "어떤 파일을 여시겠습니까?";
    [SerializeField] string deleteTitle = "어떤 파일을 지우시겠습니까?";
    [SerializeField] TMP_Text deleteModeButtonText; //선택: 삭제 버튼 글자. 모드에 따라 아래 두 문구로 바뀐다
    [SerializeField] string deleteText = "삭제";
    [SerializeField] string deleteDoneText = "취소";

    //슬롯을 고르면 슬롯 번호를 알린다. (TitleMenu가 구독)
    public event Action<int> OnSlotSelected;
    //슬롯을 삭제하면 남은 슬롯 개수를 알린다. (TitleMenu가 이어하기 버튼 갱신에 사용)
    public event Action<int> OnSlotDeleted;

    public bool IsOpen => Panel.activeSelf;
    public bool IsDeleteMode { get; private set; }
    GameObject Panel => panel != null ? panel : gameObject;

    readonly List<SaveSlotUI> slotUIs = new List<SaveSlotUI>();
    readonly Dictionary<int, SaveSlotInfo> slotInfos = new Dictionary<int, SaveSlotInfo>();

    void Awake()
    {
        if (deleteModeButton != null) deleteModeButton.onClick.AddListener(ToggleDeleteMode);
        if (deleteModeButton != null && deletePopup == null)
        {
            Debug.LogWarning("[세이브 슬롯] 삭제 확인 창(SaveDeletePopup)이 연결되지 않아 삭제 기능을 쓸 수 없습니다.");
        }
        if (deletePopup != null) deletePopup.Close();
    }

    public void Open()
    {
        Panel.SetActive(true);
        SetDeleteMode(false);
        Refresh();
    }

    //닫기 버튼에 연결해도 된다.
    public void Close()
    {
        SetDeleteMode(false);
        Panel.SetActive(false);
    }

    public void Refresh()
    {
        if (slotPrefab == null || content == null)
        {
            Debug.LogWarning("[세이브 슬롯] 슬롯 프리팹 또는 Content가 연결되지 않았습니다.");
            return;
        }

        //이전에 만든 칸(그리고 Content 안에 놓아 둔 견본 칸)을 지운다
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Destroy(content.GetChild(i).gameObject);
        }
        slotUIs.Clear();
        slotInfos.Clear();

        List<SaveSlotInfo> slots = SaveSystem.GetSlots();
        foreach (SaveSlotInfo info in slots)
        {
            SaveSlotUI slot = Instantiate(slotPrefab, content);
            slot.Setup(info, OnSlotClicked);
            slot.SetDeleteMode(IsDeleteMode);
            slotUIs.Add(slot);
            slotInfos[info.Id] = info;
        }

        if (emptyMessage != null) emptyMessage.SetActive(slots.Count == 0);
        if (deleteModeButton != null) deleteModeButton.interactable = slots.Count > 0;
        if (slots.Count == 0) SetDeleteMode(false);
        Debug.Log($"[세이브 슬롯] 목록 갱신: {slots.Count}개");
    }

    //Delete Mode Button 칸에 연결하면 코드가 알아서 등록한다. 버튼 On Click에도 이 메서드를 연결하면 한 번 누를 때 두 번 바뀌므로 둘 중 하나만 쓸 것.
    public void ToggleDeleteMode()
    {
        SetDeleteMode(!IsDeleteMode);
    }

    public void SetDeleteMode(bool on)
    {
        if (on && deletePopup == null) on = false; //확인 창 없이 삭제하지 않는다
        IsDeleteMode = on;

        foreach (SaveSlotUI slot in slotUIs)
        {
            if (slot != null) slot.SetDeleteMode(on);
        }
        if (titleText != null) titleText.text = on ? deleteTitle : openTitle;
        if (deleteModeButtonText != null) deleteModeButtonText.text = on ? deleteDoneText : deleteText;
        if (!on && deletePopup != null && deletePopup.IsOpen) deletePopup.Close();
    }

    void OnSlotClicked(int slotId)
    {
        if (!IsDeleteMode)
        {
            OnSlotSelected?.Invoke(slotId);
            return;
        }

        if (deletePopup.IsOpen) return;
        if (!slotInfos.TryGetValue(slotId, out SaveSlotInfo info)) return;
        deletePopup.Open(info, DeleteSlot);
    }

    void DeleteSlot(int slotId)
    {
        SaveSystem.DeleteSlot(slotId);

        //실패해도(밖에서 이미 지워짐 등) 목록과 이어하기 버튼을 실제 파일 상태에 맞춘다. 남은 슬롯이 없으면 여기서 삭제 모드가 꺼진다
        Refresh();
        OnSlotDeleted?.Invoke(slotInfos.Count);
    }
}
