using TMPro;
using UnityEngine;
using UnityEngine.UI;

//정산 화면의 광물 한 칸. (정산 슬롯 프리팹 루트에 붙인다)
//광물 아이콘, 이름, 획득 수량(x200)을 표시한다. 목록은 SettlementUI가 만든다.
public class SettlementSlotUI : MonoBehaviour
{
    [Header("표시")]
    [SerializeField] Image iconImage;      //광물 아이콘을 넣을 빈 Image
    [SerializeField] TMP_Text nameText;    //광물 이름 (예: 구리)
    [SerializeField] TMP_Text countText;   //획득 수량 (예: x200)

    [Header("형식")]
    [SerializeField] string countFormat = "x{0}"; //{0} 자리에 수량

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
}
