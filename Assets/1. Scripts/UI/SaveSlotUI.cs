using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//불러오기 화면의 세이브 슬롯 한 칸. (Save 프리팹 루트에 붙인다)
//파일 이름, 일차, 저장 날짜(현실 시간)를 표시하고, 누르면 그 슬롯으로 게임을 시작한다.
//파일 이름은 새로하기 때만 정하므로 여기서는 보여주기만 한다.
public class SaveSlotUI : MonoBehaviour
{
    [Header("표시")]
    [SerializeField] TMP_Text nameText;         //파일 이름 (예: 파일1)
    [SerializeField] TMP_Text dayText;          //일차 (예: 7일차)
    [SerializeField] TMP_Text dateText;         //저장 날짜 (예: 26.11.14)
    [SerializeField] Button button;             //슬롯 선택 버튼. 비워두면 같은 오브젝트에서 찾는다
    [SerializeField] GameObject deleteMarker;   //선택: 삭제 모드일 때만 켜지는 표시 (빨간 테두리, X 아이콘 등)

    [Header("형식")]
    [SerializeField] string dayFormat = "{0}일차";     //{0} 자리에 일차 숫자
    [SerializeField] string dateFormat = "yy.MM.dd";   //날짜 형식 (yyyy = 4자리 연도)
    [SerializeField] string noDateText = "--.--.--";   //저장 시각 기록이 없는 세이브(슬롯 방식 이전 파일)

    int slotId;
    Action<int> onSelected;

    void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(Select);
        else Debug.LogWarning($"[세이브 슬롯] {name}에 Button이 없어 슬롯을 선택할 수 없습니다.");
    }

    //목록이 만들어질 때 SaveSlotList가 호출한다.
    public void Setup(SaveSlotInfo info, Action<int> onSelected)
    {
        slotId = info.Id;
        this.onSelected = onSelected;

        if (nameText != null) nameText.text = info.DisplayName;
        if (dayText != null) dayText.text = string.Format(dayFormat, info.Day);
        if (dateText != null)
        {
            dateText.text = info.SavedAt > DateTime.MinValue
                ? info.SavedAt.ToString(dateFormat, CultureInfo.InvariantCulture)
                : noDateText;
        }
    }

    //삭제 모드 표시
    public void SetDeleteMode(bool on)
    {
        if (deleteMarker != null) deleteMarker.SetActive(on);
    }

    //삭제 확인 창의 미리보기용. 모양은 그대로 두고 클릭만 막는다.
    //(Button.interactable을 끄면 회색으로 바뀌므로, 클릭만 막는 CanvasGroup을 쓴다)
    public void SetPreviewOnly()
    {
        onSelected = null;
        if (deleteMarker != null) deleteMarker.SetActive(false);

        CanvasGroup group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
    }

    void Select()
    {
        onSelected?.Invoke(slotId);
    }
}
