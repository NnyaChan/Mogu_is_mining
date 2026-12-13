using TMPro;
using UnityEngine;
using UnityEngine.UI;

//정산 화면의 광물 한 칸. (정산 슬롯 프리팹 루트에 붙인다)
//광물 아이콘, 이름, 획득 수량(x200)을 표시한다. 목록은 SettlementUI가 만든다.
//목록 맨 위의 총 골드 칸도 같은 컴포넌트를 쓴다 (SetupTotal).
public class SettlementSlotUI : MonoBehaviour
{
    [Header("표시")]
    [SerializeField] Image iconImage;      //광물 아이콘을 넣을 빈 Image
    [SerializeField] TMP_Text nameText;    //광물 이름 (예: 구리)
    [SerializeField] TMP_Text countText;   //획득 수량 (예: x200)

    [Header("형식")]
    [SerializeField] string countFormat = "x{0}"; //{0} 자리에 수량
    [SerializeField] string totalName = "총 골드";  //총 골드 칸 이름
    [SerializeField] string totalFormat = "{0}G";   //총 골드 칸 금액. {0} 자리에 오늘 번 골드 합계

    //목록이 만들어질 때 SettlementUI가 호출한다.
    public void Setup(SettlementLine line)
    {
        if (nameText != null) nameText.text = BlockCatalog.GetDisplayName(line.type);
        if (countText != null) countText.text = string.Format(countFormat, line.count);

        if (iconImage != null)
        {
            iconImage.sprite = line.icon;
            iconImage.enabled = line.icon != null; //아이콘이 비어 있으면 흰 사각형 대신 숨긴다
            iconImage.preserveAspect = true;
            if (line.icon == null) Debug.LogWarning($"[정산] {BlockCatalog.GetDisplayName(line.type)} 아이콘이 BlockCatalog에 없습니다.");
        }
    }

    //구조 청구서 팝업(RescuePopupUI)의 사라진 광물 칸. 수량은 lostFormat으로 적는다 (예: "- {0}" → "- 4")
    public void SetupLost(SettlementLine line, string lostFormat)
    {
        Setup(line);
        if (countText != null) countText.text = string.Format(lostFormat, line.count);
    }

    //이름·수량 글자만 바꾼다. 아이콘은 씬에 놓아 둔 그대로 둔다. (구조 청구서 팝업의 구출비용 칸)
    public void SetTexts(string name, string count)
    {
        if (nameText != null) nameText.text = name;
        if (countText != null) countText.text = count;
    }

    //아이콘만 바꾼다 (구조 청구서 팝업의 구출비용 칸에 골드 아이콘). icon이 없으면 아이콘 자리를 숨긴다
    public void SetIcon(Sprite icon)
    {
        if (iconImage == null) return;
        iconImage.sprite = icon;
        iconImage.enabled = icon != null;
        iconImage.preserveAspect = true;
    }

    //목록 맨 위 총 골드 칸. gold: 오늘 번 골드 합계, icon: 없으면 아이콘 자리를 숨긴다
    public void SetupTotal(int gold, Sprite icon)
    {
        if (nameText != null) nameText.text = totalName;
        if (countText != null) countText.text = string.Format(totalFormat, gold);

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
            iconImage.preserveAspect = true;
        }
    }
}
