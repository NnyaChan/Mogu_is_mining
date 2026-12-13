using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

//세이브 이름 입력 창. 새로하기를 누르면 TitleMenu가 열고, 확인하면 입력한 이름을 돌려준다.
//(Save Name Input Field 프리팹 루트에 붙인다)
//입력칸은 비어 있는 동안 안내문구(guideText)를 보여 주고, 클릭해야 타이핑할 수 있다.
//이름을 비우고 확인하면 기본 이름(파일N)이 된다. 이름 정리(공백 제거, 기본 이름 처리)는 SaveSystem.CreateSlot이 한다.
public class SaveNamePopup : MonoBehaviour
{
    [SerializeField] GameObject panel;           //입력 창 전체. 비워두면 이 오브젝트를 켜고 끈다
    [SerializeField] TMP_InputField nameInput;   //이름 입력칸. 글자 수 제한은 아래 maxNameLength가 덮어쓴다
    [SerializeField, Min(1)] int maxNameLength = 12; //파일 이름 최대 글자 수 (띄어쓰기 포함)
    [SerializeField] Button confirmButton;       //확인: 이 이름으로 새 게임 시작
    [SerializeField] Button cancelButton;        //선택: 취소 (창만 닫는다)
    [FormerlySerializedAs("defaultNameText")]
    [SerializeField] TMP_Text nameDisplayText;   //선택: 창에 보이는 파일 이름 (예: 파일 1 자리). 입력하는 즉시 바뀌고, 비우면 안내문구
    [SerializeField] string guideText = "파일 명을 정해주세요"; //입력칸이 비어 있을 때 보이는 안내문구 (placeholder)

    Action<string> onConfirm;
    string shownName;   //nameDisplayText에 마지막으로 넣은 값 (같으면 다시 넣지 않음)

    public bool IsOpen => Panel.activeSelf;
    GameObject Panel => panel != null ? panel : gameObject;

    void Awake()
    {
        if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
        else Debug.LogWarning("[세이브 이름] 확인 버튼이 연결되지 않았습니다. 입력칸에서 Enter로만 확인할 수 있습니다.");
        if (cancelButton != null) cancelButton.onClick.AddListener(Close);
        if (nameInput != null) nameInput.onSubmit.AddListener(_ => Confirm()); //Enter로도 확인
        else Debug.LogWarning("[세이브 이름] 이름 입력칸(TMP_InputField)이 연결되지 않았습니다. 기본 이름으로 시작됩니다.");

        if (nameInput != null) nameInput.characterLimit = maxNameLength;

        //TMP_InputField는 Text Component가 없으면 키 입력을 받지 않는다 (입력해도 text가 계속 비어 있음)
        if (nameInput != null && nameInput.textComponent == null)
        {
            Debug.LogError($"[세이브 이름] 입력칸 '{nameInput.name}'의 Text Component가 비어 있어 글자를 입력할 수 없습니다. " +
                           "UI > Input Field - TextMeshPro로 만들거나, Text Viewport/Text Component를 연결하세요.");
        }
        //입력칸이 직접 글자를 그리는 오브젝트를 표시용으로도 연결하면 서로 덮어쓰므로 표시용 갱신을 끈다
        if (nameInput != null && nameDisplayText != null && nameDisplayText == nameInput.textComponent)
        {
            Debug.LogWarning("[세이브 이름] Name Display Text가 입력칸의 Text Component와 같아 표시용 갱신을 끕니다.");
            nameDisplayText = null;
        }
    }

    //입력 즉시 반영. 한글은 조합 중인 글자(예: '하' 치는 중의 'ㅎ')가 nameInput.text에 아직 들어가지 않으므로,
    //입력칸에 실제로 그려지는 글자(textComponent)를 매 프레임 읽어 표시한다.
    void Update()
    {
        if (nameDisplayText == null || nameInput == null || onConfirm == null) return;
        string typed = nameInput.textComponent != null ? nameInput.textComponent.text : nameInput.text;
        typed = typed.Replace("​", ""); //TMP가 빈 입력칸에 넣는 폭 0 문자 제거
        //제한까지 채운 뒤에도 조합 중인 한글은 화면에 그려지므로, 실제로 저장될 길이까지만 표시한다
        if (typed.Length > maxNameLength) typed = typed.Substring(0, maxNameLength);
        ShowName(typed);
    }

    //창을 연다. 확인하면 onConfirm(입력한 이름)을 부른다. 빈 문자열이면 기본 이름.
    //입력칸은 자동으로 선택하지 않는다. 플레이어가 입력칸을 클릭해야 타이핑이 시작된다.
    public void Open(Action<string> onConfirm)
    {
        this.onConfirm = onConfirm;
        if (nameInput != null && nameInput.placeholder is TMP_Text placeholder) placeholder.text = guideText;

        shownName = null;
        ShowName("");
        Panel.SetActive(true);
        if (nameInput != null)
        {
            nameInput.SetTextWithoutNotify("");
            nameInput.DeactivateInputField();
        }
        //새로하기 버튼이 선택된 채로 남아 Enter로 다시 눌리지 않게 선택을 비운다
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    //취소 버튼에 연결해도 된다.
    public void Close()
    {
        onConfirm = null;
        Panel.SetActive(false);
    }

    void ShowName(string typed)
    {
        if (nameDisplayText == null) return;
        string value = string.IsNullOrWhiteSpace(typed) ? guideText : typed.Trim();
        if (value == shownName) return;
        shownName = value;
        nameDisplayText.text = value;
    }

    void Confirm()
    {
        if (onConfirm == null) return; //닫힌 뒤 Enter 등 중복 호출 방지
        Action<string> callback = onConfirm;
        string value = nameInput != null ? nameInput.text : "";
        Close();
        callback(value);
    }
}
