using UnityEngine;

//아이템 데이터 (06_Items.md): 아이템 효과 수치. 값은 인스펙터에서 관리한다.
//GameManager가 참조를 들고 있고, 다른 스크립트는 GameManager.Instance.ItemCatalog로 읽는다.
//상점 기능을 만들 때 가격·아이콘·이름·설명 같은 항목을 이 에셋에 추가해서 쓴다.
[CreateAssetMenu(fileName = "ItemCatalog", menuName = "MyGame/Item Catalog")]
public class ItemCatalog : ScriptableObject
{
    public const int DynamiteLevelCount = 3; //다이너마이트 Lv1~3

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

        int radiusCells = DynamiteLevelCount * BlockCatalog.FloorCount;
        if (dynamiteRadius == null || dynamiteRadius.Length != radiusCells)
            Debug.LogWarning($"[아이템] {name}: dynamiteRadius는 {radiusCells}칸(Lv1~3 × 1층~5층)이어야 합니다.");
    }
}
