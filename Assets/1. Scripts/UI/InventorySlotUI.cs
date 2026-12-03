using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//눌러서 쓰는 인벤토리 칸 하나. (보조배터리·에너지 음료·커피 칸, 다이너마이트 펼침 패널 안의 Lv1~3 그림에 붙인다)
//이 오브젝트에 Raycast Target이 켜진 Image가 있어야 클릭된다. 아이콘은 씬의 Image에 직접 넣어 둔다.
//이 스크립트는 개수 표시와 클릭만 맡는다. 어떤 아이템 칸인지는 InventoryUI가 정해 준다.
//마우스가 칸 위에 있을 때 채굴을 막는 것은 InventoryUI가 맡는다.
public class InventorySlotUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] Image iconImage;      //선택: 아이템 아이콘 Image (개수 0이면 어둡게)
    [SerializeField] TMP_Text countText;   //선택: 보유 개수 (예: x2). 다이너마이트 Lv1~3처럼 개수를 따로 안 보여주는 칸은 비워 둔다
    [SerializeField] string countFormat = "x{0}";                         //{0} 자리에 개수
    [SerializeField] Color emptyColor = new Color(0.35f, 0.35f, 0.35f, 1f); //개수 0일 때 아이콘 색

    InventoryUI owner;
    int count;

    public string ItemId { get; private set; }

    public void Setup(InventoryUI owner, string id)
    {
        this.owner = owner;
        ItemId = id;
    }

    public void SetCount(int value)
    {
        count = value;
        if (countText != null) countText.text = string.Format(countFormat, count);
        if (iconImage != null) iconImage.color = count > 0 ? Color.white : emptyColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (count <= 0) return; //개수 0이면 클릭 불가
        if (owner != null) owner.RequestUse(ItemId);
    }
}
