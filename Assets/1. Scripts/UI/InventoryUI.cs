using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//채굴 화면에 항상 보이는 인벤토리. (칸들의 부모 오브젝트 = Item_list에 붙인다. 이 오브젝트에 Raycast Target이 켜진 Image가 있어야 한다)
//화면 구성: 다이너마이트 칸(토글로 Lv1~3 패널을 펼침) + 보조배터리 + 에너지 음료 + 커피.
//slots에는 실제로 눌러서 쓰는 칸 6개를 순서대로 연결한다 (ItemTable.Consumables 순서):
//  다이너마이트 Lv1, Lv2, Lv3(펼침 패널 안의 그림) → 보조배터리 → 에너지 음료 → 커피
//다이너마이트 칸에는 Lv1~3 합산 개수를 표시하고, 다이너마이트를 쓰거나 광산을 나오면 토글을 꺼서 패널을 닫는다.
//Inventory의 보유량 변경 이벤트를 받아 개수를 갱신한다.
public class InventoryUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("순서: 다이너마이트 Lv1, Lv2, Lv3, 일회용 보조배터리, 에너지 음료, 커피")]
    [SerializeField] InventorySlotUI[] slots = new InventorySlotUI[6];

    [Header("다이너마이트 칸 (토글로 Lv1~3 패널을 펼친다)")]
    [SerializeField] Toggle dynamiteToggle;           //패널을 여닫는 토글. 끄면 토글 이벤트(SetActive)가 패널을 닫는다
    [SerializeField] TMP_Text dynamiteCountText;      //Lv1~3 합산 개수
    [SerializeField] string dynamiteCountFormat = "{0}"; //{0} 자리에 개수
    [SerializeField] Image dynamiteIconImage;         //선택: 다이너마이트 칸 아이콘 (합산 0개면 어둡게)
    [SerializeField] Color emptyColor = new Color(0.35f, 0.35f, 0.35f, 1f); //합산 0개일 때 아이콘 색 (InventorySlotUI와 같게)

    Inventory inventory;
    ZoneDetector zone;

    //마우스가 인벤토리(칸·토글·펼친 패널 포함) 위에 있는가. TileBreaker가 읽어서 클릭이 채굴로 이어지지 않게 한다.
    //자식 위로 들어가도 부모인 이 오브젝트에 Enter가 오므로, 펼친 패널이 칸 밖으로 나와 있어도 막힌다.
    public bool IsPointerOver { get; private set; }

    void Awake()
    {
        inventory = FindAnyObjectByType<Inventory>();
        zone = FindAnyObjectByType<ZoneDetector>();
        if (inventory == null) Debug.LogError("[인벤토리] 씬에 Inventory가 없습니다. 칸을 눌러도 아이템이 사용되지 않습니다.");
        if (dynamiteToggle == null) Debug.LogWarning("[인벤토리] Dynamite Toggle이 연결되지 않아 다이너마이트 패널을 자동으로 닫지 못합니다.");

        if (slots.Length != ItemTable.Consumables.Length)
            Debug.LogError($"[인벤토리] slots는 {ItemTable.Consumables.Length}칸이어야 합니다. (지금 {slots.Length}칸)");

        for (int i = 0; i < slots.Length && i < ItemTable.Consumables.Length; i++)
        {
            if (slots[i] == null) Debug.LogError($"[인벤토리] slots {i}번 칸이 연결되지 않았습니다. ({ItemTable.Consumables[i]})");
            else slots[i].Setup(this, ItemTable.Consumables[i]);
        }
    }

    void OnEnable()
    {
        if (inventory != null) inventory.OnItemCountChanged += OnItemCountChanged;
        if (zone != null) zone.OnInMineChanged += OnInMineChanged;

        foreach (InventorySlotUI slot in slots)
        {
            if (slot != null) slot.SetCount(GetCount(slot.ItemId));
        }
        RefreshDynamiteTotal();
    }

    void OnDisable()
    {
        if (inventory != null) inventory.OnItemCountChanged -= OnItemCountChanged;
        if (zone != null) zone.OnInMineChanged -= OnInMineChanged;
        IsPointerOver = false;
    }

    int GetCount(string id)
    {
        return inventory != null ? inventory.GetCount(id) : 0;
    }

    void OnItemCountChanged(string id, int count)
    {
        foreach (InventorySlotUI slot in slots)
        {
            if (slot != null && slot.ItemId == id) slot.SetCount(count);
        }
        if (ItemTable.GetDynamiteLevel(id) > 0) RefreshDynamiteTotal();
    }

    //다이너마이트 칸 갱신: 합산 개수(Lv1 + Lv2 + Lv3) 표시.
    //합산 0개면 다른 칸처럼 비활성화: 아이콘 어둡게 + 토글을 못 누르게 하고, 열려 있던 패널은 닫는다.
    void RefreshDynamiteTotal()
    {
        int total = GetCount(ItemTable.Dynamite1) + GetCount(ItemTable.Dynamite2) + GetCount(ItemTable.Dynamite3);
        bool has = total > 0;

        if (dynamiteCountText != null) dynamiteCountText.text = string.Format(dynamiteCountFormat, total);
        if (dynamiteIconImage != null) dynamiteIconImage.color = has ? Color.white : emptyColor;
        if (!has) CloseDynamitePanel();
        if (dynamiteToggle != null) dynamiteToggle.interactable = has;
    }

    //광산을 나오면 펼친 패널을 닫는다
    void OnInMineChanged(bool inMine)
    {
        if (!inMine) CloseDynamitePanel();
    }

    //토글을 끄면 토글 이벤트(SetActive false)가 패널을 닫는다
    void CloseDynamitePanel()
    {
        if (dynamiteToggle != null && dynamiteToggle.isOn) dynamiteToggle.isOn = false;
    }

    //칸 클릭 시 InventorySlotUI가 호출한다.
    public void RequestUse(string id)
    {
        if (inventory == null) return;
        bool used = inventory.TryUse(id);
        if (used && ItemTable.GetDynamiteLevel(id) > 0) CloseDynamitePanel(); //다이너마이트를 쓰면 패널을 닫는다
    }

    public void OnPointerEnter(PointerEventData eventData) { IsPointerOver = true; }
    public void OnPointerExit(PointerEventData eventData) { IsPointerOver = false; }
}
