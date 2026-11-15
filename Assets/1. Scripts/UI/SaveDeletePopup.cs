using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//세이브 삭제 확인 창. 불러오기 화면의 삭제 모드에서 슬롯을 누르면 SaveSlotList가 연다.
//고른 슬롯을 기존 슬롯 프리팹(Save)으로 한 칸 그려 보여주고, 확인하면 onConfirm(슬롯 번호)을 부른다.
//(Save Delete Popup 오브젝트 루트에 붙인다. 실제 삭제는 SaveSlotList가 SaveSystem.DeleteSlot으로 한다)
public class SaveDeletePopup : MonoBehaviour
{
    [SerializeField] GameObject panel;          //확인 창 전체. 비워두면 이 오브젝트를 켜고 끈다
    [SerializeField] SaveSlotUI slotPrefab;     //미리보기로 그릴 슬롯 프리팹 (Save 프리팹. 목록과 같은 것)
    [SerializeField] Transform previewParent;   //미리보기 칸이 들어갈 자리 (빈 RectTransform)
    [SerializeField] TMP_Text messageText;      //선택: 확인 문구
    [SerializeField] string messageFormat = "{0}을(를) 삭제하시겠습니까?\n삭제한 파일은 되돌릴 수 없습니다."; //{0} 자리에 파일 이름
    [SerializeField] Button confirmButton;      //삭제
    [SerializeField] Button cancelButton;       //취소 (창만 닫는다)

    Action<int> onConfirm;
    int slotId;
    SaveSlotUI preview;

    public bool IsOpen => Panel.activeSelf;
    GameObject Panel => panel != null ? panel : gameObject;

    void Awake()
    {
        if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
        else Debug.LogWarning("[세이브 삭제] 삭제 버튼이 연결되지 않았습니다. 세이브를 삭제할 수 없습니다.");
        if (cancelButton != null) cancelButton.onClick.AddListener(Close);
    }

    //창을 연다. 확인하면 onConfirm(슬롯 번호)을 부른다.
    public void Open(SaveSlotInfo info, Action<int> onConfirm)
    {
        slotId = info.Id;
        this.onConfirm = onConfirm;

        ShowPreview(info);
        if (messageText != null) messageText.text = string.Format(messageFormat, info.DisplayName);
        Panel.SetActive(true);
    }

    //취소 버튼에 연결해도 된다.
    public void Close()
    {
        onConfirm = null;
        ClearPreview();
        Panel.SetActive(false);
    }

    void ShowPreview(SaveSlotInfo info)
    {
        ClearPreview();
        if (slotPrefab == null || previewParent == null)
        {
            Debug.LogWarning("[세이브 삭제] 미리보기 슬롯 프리팹 또는 자리(Preview Parent)가 연결되지 않아 파일 정보를 표시하지 않습니다.");
            return;
        }

        preview = Instantiate(slotPrefab, previewParent);
        preview.Setup(info, null);
        preview.SetPreviewOnly();
    }

    void ClearPreview()
    {
        if (preview != null) Destroy(preview.gameObject);
        preview = null;
    }

    void Confirm()
    {
        if (onConfirm == null) return; //닫힌 뒤 중복 호출 방지
        Action<int> callback = onConfirm;
        int id = slotId;
        Close();
        callback(id);
    }
}
