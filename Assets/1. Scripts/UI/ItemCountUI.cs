using TMPro;
using UnityEngine;
using UnityEngine.UI;

//소모 아이템 보유 개수를 보여주기만 하는 칸. (상점 화면의 Item_Number 등에 붙인다)
//InventorySlotUI와 같은 방식(개수 글자 + 0개면 아이콘 어둡게)으로 표시하지만 클릭·사용 기능은 없다.
//어떤 아이템을 보여줄지는 인스펙터의 item에서 고른다 (다이너마이트는 Lv1~3 합산도 고를 수 있다).
//보유량이 바뀌면(Inventory.OnItemCountChanged) 또는 상점에서 물건을 사면(ShopUI.OnPurchased) 다시 계산한다.
public class ItemCountUI : MonoBehaviour
{
    //보여줄 아이템. 순서는 ItemTable.Consumables와 같고, 맨 끝은 다이너마이트 Lv1~3 합산
    public enum Target { Dynamite1, Dynamite2, Dynamite3, Battery, EnergyDrink, Coffee, DynamiteTotal }

    [SerializeField] Target item = Target.Battery;
    [SerializeField] TMP_Text countText;   //보유 개수 글자. 비워 두면 이 오브젝트(또는 자식)의 TMP_Text를 찾는다
    [SerializeField] string countFormat = "{0}"; //{0} 자리에 개수
    [SerializeField] Image iconImage;      //선택: 아이템 아이콘 Image (개수 0이면 어둡게)
    [SerializeField] Color emptyColor = new Color(0.35f, 0.35f, 0.35f, 1f); //개수 0일 때 아이콘 색 (InventorySlotUI와 같게)
    [Tooltip("켜면 오늘 상점에서 산 배송 대기 개수(내일 도착)도 더해서 보여준다")]
    [SerializeField] bool includePending = true;

    Inventory inventory;
    ShopUI shop;

    void Awake()
    {
        inventory = FindAnyObjectByType<Inventory>();
        shop = FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
        if (countText == null) countText = GetComponentInChildren<TMP_Text>(true);
        if (countText == null) Debug.LogWarning($"[아이템 개수] {name}: 개수를 표시할 TMP_Text가 없습니다.");
    }

    void OnEnable()
    {
        if (inventory != null) inventory.OnItemCountChanged += OnItemCountChanged;
        if (shop != null) shop.OnPurchased += OnPurchased;
        Refresh();
    }

    void OnDisable()
    {
        if (inventory != null) inventory.OnItemCountChanged -= OnItemCountChanged;
        if (shop != null) shop.OnPurchased -= OnPurchased;
    }

    void OnItemCountChanged(string id, int count) { Refresh(); }
    void OnPurchased(string id) { Refresh(); }

    //개수를 다시 계산해서 표시한다
    public void Refresh()
    {
        int count = GetCount();
        if (countText != null) countText.text = string.Format(countFormat, count);
        if (iconImage != null) iconImage.color = count > 0 ? Color.white : emptyColor;
    }

    int GetCount()
    {
        if (item == Target.DynamiteTotal)
            return GetCount(ItemTable.Dynamite1) + GetCount(ItemTable.Dynamite2) + GetCount(ItemTable.Dynamite3);
        return GetCount(ItemTable.Consumables[(int)item]);
    }

    int GetCount(string id)
    {
        PlayerData data = GameManager.Instance != null ? GameManager.Instance.Data : null;
        if (data == null) return 0;
        int count = data.GetItemCount(id);
        if (includePending) count += data.GetPendingCount(id);
        return count;
    }
}
