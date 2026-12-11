using System;
using System.Collections.Generic;
using UnityEngine;

//상점 품목 한 줄. id는 ItemTable의 ID (소모 아이템 ID, pickaxe_2 ~ pickaxe_6, claw_1 ~ claw_3, 엔딩 아이템 meteor)
[Serializable]
public class ShopEntry
{
    [Tooltip("ItemTable의 ID. 한 번 정하면 바꾸지 않는다 (배송 대기 목록에 저장됨)")]
    public string id;
    [Tooltip("상점에 보이는 이름. 언제든 바꿔도 된다")]
    public string displayName;
    public Sprite icon;
    [Min(0)] public int price;
    [TextArea] public string description;
}

//아이템 데이터 (06_Items.md): 아이템 효과 수치 + 상점 품목. 값은 인스펙터에서 관리한다.
//GameManager가 참조를 들고 있고, 다른 스크립트는 GameManager.Instance.ItemCatalog로 읽는다.
[CreateAssetMenu(fileName = "ItemCatalog", menuName = "MyGame/Item Catalog")]
public class ItemCatalog : ScriptableObject
{
    public const int DynamiteLevelCount = 3; //다이너마이트 Lv1~3

    [Header("곡괭이 (영구): 손에 든 스프라이트 [곡괭이 단계]")]
    [Tooltip("순서: Lv1(기본 지급) ~ Lv6(마법봉). 플레이어 앞·뒷모습 모델의 Weapon 스프라이트가 지금 단계의 것으로 바뀐다.")]
    //상점 품목(pickaxe_N)의 아이콘이 비어 있으면 이 스프라이트를 아이콘으로 쓴다")]
    public Sprite[] pickaxeSprites = new Sprite[BlockCatalog.ToolLevelCount];

    [Header("클로 (영구): 벽타기 속도 배율 [클로 단계]")]
    [Tooltip("순서: 없음(0), 클로 +1, +2, +3. 벽타기 속도 = 기본 속도 × 배율")]
    public float[] clawClimbMultipliers = { 1f, 1.1f, 1.2f, 1.3f };

    [Header("일회용 보조배터리")]
    [Tooltip("랜턴 회복 칸 수 (최대치를 넘지 않음)")]
    [Min(1)] public int batteryRestoreSegments = 3;

    [Header("에너지 음료: 채굴 속도 증가 (지속 효과)")]
    [Tooltip("지속 시간(초). 효과 중에 또 쓰면 남은 시간에 더해진다")]
    [Min(0.1f)] public float energyDrinkDuration = 20f;
    [Tooltip("채굴 속도 배율. 채굴 시간 ÷ 이 값 (1.2 → 1.2초가 1.0초)")]
    [Min(1f)] public float energyDrinkMiningSpeed = 1.2f;

    [Header("커피: 이동 속도 증가 (지속 효과, 걷기 + 벽타기)")]
    [Tooltip("지속 시간(초). 효과 중에 또 쓰면 남은 시간에 더해진다")]
    [Min(0.1f)] public float coffeeDuration = 10f;
    [Tooltip("이동 속도 배율 (1.2 = +20%)")]
    [Min(1f)] public float coffeeMoveSpeed = 1.2f;

    [Header("다이너마이트: 파괴 반경(칸) [단계 × 층]  0 = 사용 불가")]
    [Tooltip("열: 1층~5층 / 행: Lv1~Lv3. 반경 r = 상하좌우 r칸 (r = 3 → 지름 7칸). 0이면 그 층에서는 아이템만 소모되고 블록은 안 부서짐")]
    public int[] dynamiteRadius =
    {
        3, 2, 1, 0, 0, //Lv1
        5, 4, 3, 2, 0, //Lv2
        7, 6, 5, 4, 3, //Lv3
    };

    [Header("다이너마이트: 던질 때 손에 든 스프라이트 [단계]")]
    [Tooltip("순서: Lv1 ~ Lv3. 던지기 애니메이션의 다이너마이트 오브젝트 스프라이트가 사용한 단계의 것으로 바뀐다")]
    public Sprite[] dynamiteSprites = new Sprite[DynamiteLevelCount];

    [Header("상점 품목 (05_Economy.md). 목록 순서 = 상점 화면 순서")]
    [Tooltip("곡괭이·클로는 다음 단계 한 줄만 화면에 나온다. 아이콘·설명은 인스펙터에서 넣는다")]
    public List<ShopEntry> shopItems = new List<ShopEntry>
    {
        new ShopEntry { id = "pickaxe_2", displayName = "돌 곡괭이", price = 5 },
        new ShopEntry { id = "pickaxe_3", displayName = "곡괭이 Lv3", price = 25 },  //이름 미정 (임시)
        new ShopEntry { id = "pickaxe_4", displayName = "곡괭이 Lv4", price = 75 },  //이름 미정 (임시)
        new ShopEntry { id = "pickaxe_5", displayName = "곡괭이 Lv5", price = 150 }, //이름 미정 (임시)
        new ShopEntry { id = "pickaxe_6", displayName = "마법봉", price = 500 },
        new ShopEntry { id = "claw_1", displayName = "클로 +1", price = 50 },
        new ShopEntry { id = "claw_2", displayName = "클로 +2", price = 100 },
        new ShopEntry { id = "claw_3", displayName = "클로 +3", price = 150 },
        new ShopEntry { id = "dynamite_1", displayName = "다이너마이트 Lv1", price = 2 },
        new ShopEntry { id = "dynamite_2", displayName = "다이너마이트 Lv2", price = 15 },
        new ShopEntry { id = "dynamite_3", displayName = "다이너마이트 Lv3", price = 50 },
        new ShopEntry { id = "battery", displayName = "일회용 보조배터리", price = 50 },
        new ShopEntry { id = "energy_drink", displayName = "에너지 음료", price = 30 },
        new ShopEntry { id = "coffee", displayName = "커피", price = 20 },
    };

    //상점 품목 찾기. 없으면 null
    public ShopEntry GetShopEntry(string id)
    {
        if (shopItems == null) return null;
        return shopItems.Find(e => e != null && e.id == id);
    }

    //곡괭이 단계(1~6)의 손에 든 스프라이트. 표 밖이거나 비어 있으면 null
    public Sprite GetPickaxeSprite(int level)
    {
        int i = level - 1;
        if (pickaxeSprites == null || i < 0 || i >= pickaxeSprites.Length) return null;
        return pickaxeSprites[i];
    }

    //다이너마이트 단계(1~3)의 던질 때 스프라이트. 표 밖이거나 비어 있으면 null
    public Sprite GetDynamiteSprite(int level)
    {
        int i = level - 1;
        if (dynamiteSprites == null || i < 0 || i >= dynamiteSprites.Length) return null;
        return dynamiteSprites[i];
    }

    //상점 칸에 보일 아이콘. 품목 아이콘이 비어 있는 곡괭이는 손에 든 스프라이트를 쓴다
    public Sprite GetShopIcon(ShopEntry entry)
    {
        if (entry == null) return null;
        if (entry.icon != null) return entry.icon;
        int pickaxe = ItemTable.GetPickaxeLevel(entry.id);
        return pickaxe > 0 ? GetPickaxeSprite(pickaxe) : null;
    }

    //다이너마이트 단계(1~3)와 층 인덱스(0~4)의 파괴 반경. 표 밖이면 0 (사용 불가로 처리)
    public int GetDynamiteRadius(int level, int floorIndex)
    {
        if (level < 1 || level > DynamiteLevelCount || floorIndex < 0 || floorIndex >= BlockCatalog.FloorCount) return 0;
        int i = (level - 1) * BlockCatalog.FloorCount + floorIndex;
        if (dynamiteRadius == null || i >= dynamiteRadius.Length) return 0;
        return Mathf.Max(0, dynamiteRadius[i]);
    }

    //클로 단계(0~3)의 벽타기 속도 배율. 표가 비었거나 단계가 범위 밖이면 1 (효과 없음)
    //매 프레임 읽으므로 로그를 남기지 않는다. 표 길이 확인은 OnValidate에서 한다.
    public float GetClawClimbMultiplier(int clawLevel)
    {
        if (clawClimbMultipliers == null || clawLevel < 0 || clawLevel >= clawClimbMultipliers.Length) return 1f;
        return clawClimbMultipliers[clawLevel];
    }

    void OnValidate()
    {
        int need = PlayerData.MaxClawLevel + 1;
        if (clawClimbMultipliers == null || clawClimbMultipliers.Length != need)
            Debug.LogWarning($"[아이템] {name}: clawClimbMultipliers는 {need}칸(없음, +1, +2, +3)이어야 합니다.");

        if (pickaxeSprites == null || pickaxeSprites.Length != BlockCatalog.ToolLevelCount)
            Debug.LogWarning($"[아이템] {name}: pickaxeSprites는 {BlockCatalog.ToolLevelCount}칸(곡괭이 Lv1~Lv6)이어야 합니다.");

        int radiusCells = DynamiteLevelCount * BlockCatalog.FloorCount;
        if (dynamiteRadius == null || dynamiteRadius.Length != radiusCells)
            Debug.LogWarning($"[아이템] {name}: dynamiteRadius는 {radiusCells}칸(Lv1~3 × 1층~5층)이어야 합니다.");

        if (dynamiteSprites == null || dynamiteSprites.Length != DynamiteLevelCount)
            Debug.LogWarning($"[아이템] {name}: dynamiteSprites는 {DynamiteLevelCount}칸(다이너마이트 Lv1~Lv3)이어야 합니다.");

        if (shopItems != null)
        {
            HashSet<string> seen = new HashSet<string>();
            foreach (ShopEntry e in shopItems)
            {
                if (e == null) continue;
                if (!ItemTable.IsKnown(e.id)) Debug.LogWarning($"[상점] {name}: 알 수 없는 상점 품목 ID '{e.id}' (ItemTable에 없음)");
                else if (!seen.Add(e.id)) Debug.LogWarning($"[상점] {name}: 상점 품목 ID '{e.id}'가 두 번 들어 있습니다.");
            }
        }
    }
}
