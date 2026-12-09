using TMPro;
using UnityEngine;
using UnityEngine.UI;

//상점 화면의 품목 한 줄. (상점 슬롯 프리팹 루트에 붙인다)
//아이콘, 이름, 가격, 구매 버튼을 표시한다. 목록은 ShopUI가 만든다.
public class ShopSlotUI : MonoBehaviour
{
    [Header("표시")]
    [SerializeField] Image iconImage;          //품목 아이콘을 넣을 빈 Image
    [SerializeField] TMP_Text nameText;        //품목 이름 (예: 커피)
    [SerializeField] TMP_Text priceText;       //가격 (예: 20G)
    [SerializeField] TMP_Text descriptionText; //선택: 설명
    [SerializeField] Button buyButton;         //구매 버튼

    [Header("형식")]
    [SerializeField] string priceFormat = "{0}G"; //{0} 자리에 가격

    public ShopEntry Entry { get; private set; }
    ShopUI owner;

    //목록이 만들어질 때 ShopUI가 호출한다.
    public void Setup(ShopUI owner, ShopEntry entry)
    {
        this.owner = owner;
        Entry = entry;

        if (nameText != null) nameText.text = entry.displayName;
        if (priceText != null) priceText.text = string.Format(priceFormat, entry.price);
        if (descriptionText != null) descriptionText.text = entry.description;

        if (iconImage != null)
        {
            //아이콘이 비어 있는 곡괭이는 ItemCatalog의 곡괭이 스프라이트를 쓴다
            ItemCatalog catalog = GameManager.Instance != null ? GameManager.Instance.ItemCatalog : null;
            Sprite icon = catalog != null ? catalog.GetShopIcon(entry) : entry.icon;
            iconImage.sprite = icon;
            iconImage.enabled = icon != null; //아이콘이 비어 있으면 흰 사각형 대신 숨긴다
            iconImage.preserveAspect = true;
        }

        if (buyButton == null) Debug.LogWarning($"[상점] {entry.displayName} 칸에 구매 버튼이 연결되지 않았습니다.");
        else buyButton.onClick.AddListener(OnBuy);
    }

    //구매 가능 여부에 따라 버튼을 켜고 끈다
    public void SetBuyable(bool buyable)
    {
        if (buyButton != null) buyButton.interactable = buyable;
    }

    void OnBuy()
    {
        if (owner != null) owner.Buy(this);
    }
}
