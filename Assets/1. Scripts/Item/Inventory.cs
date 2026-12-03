using System;
using UnityEngine;

//소모 아이템 사용 처리. (MainScene에 하나 둔다)
//인벤토리 칸 클릭 → TryUse → 사용 조건 확인 → 효과 실행 → 보유량 1 감소 → OnItemCountChanged.
//보유량은 GameManager.Data(PlayerData)에 있고, 하루 종료 때 자동저장된다.
public class Inventory : MonoBehaviour
{
    //보유량이 바뀌었을 때 (아이템 ID, 바뀐 개수). InventoryUI가 구독한다.
    public event Action<string, int> OnItemCountChanged;

    ZoneDetector zone;       //지상에서는 아이템을 쓸 수 없다 (광산 안 = InMine)
    LanternManager lantern;  //보조배터리: 랜턴 회복
    BuffManager buffs;       //에너지 음료·커피: 지속 효과
    DynamiteThrower dynamite; //다이너마이트: 던지기 + 범위 파괴

    //아이템 효과 수치. GameManager가 들고 있다 (없으면 null)
    static ItemCatalog Catalog => GameManager.Instance != null ? GameManager.Instance.ItemCatalog : null;

    void Awake()
    {
        zone = FindAnyObjectByType<ZoneDetector>();
        lantern = FindAnyObjectByType<LanternManager>();
        buffs = FindAnyObjectByType<BuffManager>();
        dynamite = FindAnyObjectByType<DynamiteThrower>();
    }

    public int GetCount(string id)
    {
        PlayerData data = GameManager.Instance != null ? GameManager.Instance.Data : null;
        return data != null ? data.GetItemCount(id) : 0;
    }

    //아이템 사용 요청. 실제로 사용(소모)했으면 true.
    public bool TryUse(string id)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Data == null)
        {
            Debug.LogWarning("[아이템] GameManager가 없어 아이템을 쓸 수 없습니다.");
            return false;
        }

        //공통 조건: 하루 진행 중(정산·암전 중 불가), 광산 안, 보유량 1개 이상
        if (!gm.IsPlaying)
        {
            Debug.Log($"[아이템] 하루가 끝나는 중이라 사용할 수 없음: {id}");
            return false;
        }
        if (zone == null || !zone.InMine)
        {
            Debug.Log($"[아이템] 지상에서는 사용할 수 없음: {id}");
            return false;
        }
        int count = gm.Data.GetItemCount(id);
        if (count <= 0)
        {
            Debug.Log($"[아이템] 보유량이 없음: {id}");
            return false;
        }

        //아이템별 사용 조건 확인 + 효과 실행. 조건이 안 맞으면 소모하지 않는다.
        if (!ApplyEffect(id)) return false;

        int left = gm.Data.SetItemCount(id, count - 1);
        Debug.Log($"[아이템] {id} 사용 (남은 개수 {left})");
        OnItemCountChanged?.Invoke(id, left);
        return true;
    }

    //보유량을 다른 곳(디버그 모드, 상점 등)에서 바꾼 뒤 화면을 갱신할 때 부른다.
    public void NotifyChanged(string id)
    {
        OnItemCountChanged?.Invoke(id, GetCount(id));
    }

    //아이템별 효과. 사용 조건이 안 맞으면 false (소모하지 않음).
    bool ApplyEffect(string id)
    {
        switch (id)
        {
            case ItemTable.Battery:
                return UseBattery();
            case ItemTable.EnergyDrink:
            case ItemTable.Coffee:
                return UseBuff(id);
            case ItemTable.Dynamite1:
            case ItemTable.Dynamite2:
            case ItemTable.Dynamite3:
                return UseDynamite(id);
            default:
                Debug.LogWarning($"[아이템] 등록되지 않은 아이템 ID: {id}");
                return false;
        }
    }

    //일회용 보조배터리: 랜턴 칸 회복. 이미 가득 차 있으면 소모하지 않는다.
    bool UseBattery()
    {
        ItemCatalog catalog = Catalog;
        if (catalog == null)
        {
            Debug.LogError("[아이템] ItemCatalog가 없어 보조배터리를 쓸 수 없습니다. GameManager에 연결하세요.");
            return false;
        }
        if (lantern == null)
        {
            Debug.LogWarning("[아이템] 씬에 LanternManager가 없어 보조배터리를 쓸 수 없습니다.");
            return false;
        }
        if (!lantern.RestoreSegments(catalog.batteryRestoreSegments))
        {
            Debug.Log("[아이템] 랜턴이 가득 차 있어 보조배터리를 사용하지 않음");
            return false;
        }
        return true;
    }

    //다이너마이트 Lv1~3: 던지기 → 애니메이션이 끝나면 범위 파괴. 이미 던지는 중이면 소모하지 않는다.
    //사용 불가 층이어도 던지기는 하므로 소모된다 (블록만 안 부서짐, 확정).
    bool UseDynamite(string id)
    {
        if (dynamite == null)
        {
            Debug.LogWarning($"[아이템] 씬에 DynamiteThrower가 없어 {id}를 쓸 수 없습니다.");
            return false;
        }
        return dynamite.TryThrow(ItemTable.GetDynamiteLevel(id));
    }

    //에너지 음료(채굴 속도) / 커피(이동 속도): 지속 효과를 건다. 효과 중에 또 쓰면 남은 시간에 더해진다 (사용 조건 없음).
    bool UseBuff(string id)
    {
        ItemCatalog catalog = Catalog;
        if (catalog == null)
        {
            Debug.LogError($"[아이템] ItemCatalog가 없어 {id}를 쓸 수 없습니다. GameManager에 연결하세요.");
            return false;
        }
        if (buffs == null)
        {
            Debug.LogWarning($"[아이템] 씬에 BuffManager가 없어 {id}를 쓸 수 없습니다.");
            return false;
        }

        if (id == ItemTable.EnergyDrink) buffs.Add(BuffType.MiningSpeed, catalog.energyDrinkDuration, catalog.energyDrinkMiningSpeed);
        else buffs.Add(BuffType.MoveSpeed, catalog.coffeeDuration, catalog.coffeeMoveSpeed);
        return true;
    }
}
