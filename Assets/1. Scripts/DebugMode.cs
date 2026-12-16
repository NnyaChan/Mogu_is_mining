using UnityEngine;

//디버그 모드: 체크박스를 켜면 플레이 중 인스펙터에서 일부 데이터를 실시간으로 조정할 수 있다.
//동작 방식: 매 프레임 실제 값을 인스펙터에 표시하고, 사용자가 인스펙터 값을 바꾸면 그 값을 실제 데이터에 반영한다.
//씬 오브젝트이므로 하루가 끝나 씬이 다시 로드되면 체크박스는 씬에 저장된 값으로 돌아간다.
//한 번이라도 켜면 GameManager가 디버그 세션이 되어, 이번 실행 동안의 저장은 save_debug.json에만 된다. (지금 슬롯의 세이브 파일 보호)
public class DebugMode : MonoBehaviour
{
    [SerializeField] bool debugMode = false; //켜면 아래 값들을 플레이 중에 조정할 수 있다

    [Header("플레이어 데이터 (PlayerData)")]
    [SerializeField, Range(1, BlockCatalog.ToolLevelCount)] int pickaxeLevel = 1;
    [SerializeField, Range(0, PlayerData.MaxClawLevel)] int clawLevel = 0;
    [SerializeField] int money = 0;
    [SerializeField, Min(1)] int day = 1;

    [Header("소모 아이템 보유량")]
    [Tooltip("순서: 다이너마이트 Lv1, Lv2, Lv3, 일회용 보조배터리, 에너지 음료, 커피")]
    [SerializeField, Min(0)] int[] itemCounts = new int[6];

    [Header("랜턴")]
    [SerializeField, Min(0f)] float lanternRemaining = 0f; //남은 시간(초)
    [SerializeField] bool freezeLantern = false;           //켜면 광산 안에서도 랜턴이 닳지 않는다

    //마지막으로 동기화한 값. 인스펙터 값이 이것과 다르면 사용자가 바꾼 것으로 본다.
    int lastPickaxe, lastClaw, lastMoney, lastDay;
    int[] lastItemCounts = new int[6];
    float lastLantern;
    bool lastFreeze;
    bool synced; //디버그 모드를 켠 뒤 처음 한 번은 실제 값을 가져오기만 한다

    LanternManager lantern;
    Inventory inventory; //아이템 개수를 바꾸면 인벤토리 화면을 갱신시킨다

    void Awake()
    {
#if !UNITY_EDITOR
        //빌드에서는 디버그 모드를 쓰지 않는다. 씬에 체크된 채로 저장돼 있어도 꺼서, 저장이 save_debug.json으로 빠지지 않게 한다.
        debugMode = false;
        enabled = false;
#else
        lantern = FindAnyObjectByType<LanternManager>();
        inventory = FindAnyObjectByType<Inventory>();

        //시작 화면을 거치지 않고 게임 씬을 바로 실행했으면 체크박스를 자동으로 켠다 (GameManager가 먼저 Awake된다)
        if (GameManager.Instance != null && GameManager.Instance.StartedWithoutTitle && !debugMode)
        {
            debugMode = true;
            Debug.Log("[디버그] 게임 씬을 바로 실행해 디버그 모드를 켭니다.");
        }
#endif
    }

    void Update()
    {
        if (!debugMode)
        {
            if (synced && lantern != null) lantern.Frozen = false; //디버그 모드를 끄면 랜턴 정지도 해제
            synced = false;
            return;
        }

        //켜는 순간부터 이번 실행의 저장은 디버그 파일로만 간다 (지금 슬롯의 세이브 파일 보호)
        if (GameManager.Instance != null) GameManager.Instance.BeginDebugSession();

        if (synced) ApplyChanges();
        PullFromGame();
        synced = true;
    }

    //인스펙터에서 바뀐 값만 실제 데이터에 반영한다.
    void ApplyChanges()
    {
        PlayerData data = GameManager.Instance != null ? GameManager.Instance.Data : null;
        if (data != null)
        {
            if (pickaxeLevel != lastPickaxe)
            {
                Debug.Log($"[디버그] 곡괭이 Lv{data.pickaxeLevel} → Lv{pickaxeLevel}");
                data.pickaxeLevel = pickaxeLevel;
            }
            if (clawLevel != lastClaw)
            {
                Debug.Log($"[디버그] 클로 +{data.clawLevel} → +{clawLevel}");
                data.clawLevel = clawLevel;
            }
            if (money != lastMoney)
            {
                Debug.Log($"[디버그] 소지금 {data.money}G → {money}G");
                data.money = money;
            }
            if (day != lastDay)
            {
                Debug.Log($"[디버그] 일차 {data.day} → {day}");
                data.day = day;
            }
            for (int i = 0; i < ItemTable.Consumables.Length; i++)
            {
                if (itemCounts[i] == lastItemCounts[i]) continue;
                string id = ItemTable.Consumables[i];
                int before = data.GetItemCount(id);
                int after = data.SetItemCount(id, itemCounts[i]);
                Debug.Log($"[디버그] 아이템 {id} {before}개 → {after}개");
                if (inventory != null) inventory.NotifyChanged(id);
            }
        }

        if (lantern != null)
        {
            if (!Mathf.Approximately(lanternRemaining, lastLantern))
            {
                lantern.DebugSetRemaining(lanternRemaining);
                Debug.Log($"[디버그] 랜턴 남은 시간 → {lantern.Remaining:F1}초");
            }
            if (freezeLantern != lastFreeze)
            {
                lantern.Frozen = freezeLantern;
                Debug.Log($"[디버그] 랜턴 정지 {(freezeLantern ? "켬" : "끔")}");
            }
        }
    }

    //실제 값을 인스펙터에 표시하고, 비교 기준값도 갱신한다.
    void PullFromGame()
    {
        if (GameManager.Instance != null)
        {
            PlayerData data = GameManager.Instance.Data;
            pickaxeLevel = lastPickaxe = data.pickaxeLevel;
            clawLevel = lastClaw = data.clawLevel;
            money = lastMoney = data.money;
            day = lastDay = data.day;
            if (itemCounts == null || itemCounts.Length != ItemTable.Consumables.Length) itemCounts = new int[ItemTable.Consumables.Length];
            if (lastItemCounts.Length != ItemTable.Consumables.Length) lastItemCounts = new int[ItemTable.Consumables.Length];
            for (int i = 0; i < ItemTable.Consumables.Length; i++)
            {
                itemCounts[i] = lastItemCounts[i] = data.GetItemCount(ItemTable.Consumables[i]);
            }
        }

        if (lantern != null)
        {
            lanternRemaining = lastLantern = lantern.Remaining;
            freezeLantern = lastFreeze = lantern.Frozen;
        }
    }
}
