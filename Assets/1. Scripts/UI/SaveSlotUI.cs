using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//불러오기 화면의 세이브 슬롯 한 칸. (Save 프리팹 루트에 붙인다)
//파일 이름, 일차, 저장 날짜(현실 시간)를 표시하고, 누르면 그 슬롯으로 게임을 시작한다.
//이름 입력칸(nameInput)을 연결하면 그 자리에서 파일 이름을 바꿀 수 있다.
public class SaveSlotUI : MonoBehaviour
{
    [Header("표시")]
    [SerializeField] TMP_Text nameText;         //파일 이름 (예: 파일1). 이름 입력칸만 쓸 거면 비워도 된다
    [SerializeField] TMP_InputField nameInput;  //선택: 파일 이름 입력칸. 입력을 마치면 이름이 저장된다
    [SerializeField] TMP_Text dayText;          //일차 (예: 7일차)
    [SerializeField] TMP_Text dateText;         //저장 날짜 (예: 26.11.14)
    [SerializeField] Button button;             //슬롯 선택 버튼. 비워두면 같은 오브젝트에서 찾는다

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

        if (nameInput != null) nameInput.onEndEdit.AddListener(OnNameEdited);
    }

    //목록이 만들어질 때 SaveSlotList가 호출한다.
    public void Setup(SaveSlotInfo info, Action<int> onSelected)
    {
        slotId = info.Id;
        this.onSelected = onSelected;

        SetName(info.DisplayName);
        if (dayText != null) dayText.text = string.Format(dayFormat, info.Day);
        if (dateText != null)
        {
            dateText.text = info.SavedAt > DateTime.MinValue
                ? info.SavedAt.ToString(dateFormat, CultureInfo.InvariantCulture)
                : noDateText;
        }
    }

    void Select()
    {
        onSelected?.Invoke(slotId);
    }

    //이름 입력을 마쳤을 때. 비우면 기본 이름(파일N)으로 돌아간다.
    void OnNameEdited(string value)
    {
        if (!SaveSystem.Rename(slotId, value)) return;
        SetName(SaveSystem.GetDisplayName(slotId, value == null ? "" : value.Trim()));
    }

    void SetName(string displayName)
    {
        if (nameText != null) nameText.text = displayName;
        if (nameInput != null) nameInput.SetTextWithoutNotify(displayName);
    }
}
