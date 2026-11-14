using System;
using System.Collections.Generic;
using UnityEngine;

//불러오기 화면("어떤 파일을 여시겠습니까?"). 저장된 슬롯을 스크롤 목록으로 보여준다. (Save tab 프리팹 루트에 붙인다)
//열 때마다 세이브 폴더를 다시 읽어 슬롯 칸(SaveSlotUI 프리팹)을 새로 만든다.
public class SaveSlotList : MonoBehaviour
{
    [SerializeField] GameObject panel;        //목록 창 전체. 비워두면 이 오브젝트를 켜고 끈다
    [SerializeField] SaveSlotUI slotPrefab;   //슬롯 한 칸 프리팹 (Save 프리팹)
    [SerializeField] Transform content;       //Scroll View의 Content (Vertical Layout Group 권장)
    [SerializeField] GameObject emptyMessage; //선택: 세이브가 하나도 없을 때 보여줄 오브젝트

    //슬롯을 고르면 슬롯 번호를 알린다. (TitleMenu가 구독)
    public event Action<int> OnSlotSelected;

    public bool IsOpen => Panel.activeSelf;
    GameObject Panel => panel != null ? panel : gameObject;

    public void Open()
    {
        Panel.SetActive(true);
        Refresh();
    }

    //닫기 버튼에 연결해도 된다.
    public void Close()
    {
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

        List<SaveSlotInfo> slots = SaveSystem.GetSlots();
        foreach (SaveSlotInfo info in slots)
        {
            SaveSlotUI slot = Instantiate(slotPrefab, content);
            slot.Setup(info, id => OnSlotSelected?.Invoke(id));
        }

        if (emptyMessage != null) emptyMessage.SetActive(slots.Count == 0);
        Debug.Log($"[세이브 슬롯] 목록 갱신: {slots.Count}개");
    }
}
