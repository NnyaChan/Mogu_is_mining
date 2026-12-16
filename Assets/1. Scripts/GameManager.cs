using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Playing, //채굴 진행 중
    Ending,  //일차 종료 연출 중 (입력/랜턴 정지)
    Cutscene //시작 컷신 재생 중 (입력/랜턴 정지. 설정 창은 열 수 있고, 열면 컷신도 멈춘다)
}

[DefaultExecutionOrder(-100)] //다른 스크립트가 PlayerData를 읽기 전에 세이브를 먼저 불러온다
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; } //싱글톤 사용으로 접근성 높임

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing && !IsPaused; //일시정지(설정 창) 중에도 false → 이동·채굴·랜턴·아이템이 멈춘다
    public bool IsPaused { get; private set; } //설정 창이 열려 게임이 멈춘 상태 (SetPaused)
    public PlayerData Data { get; private set; } //세이브 대상 플레이어 데이터. 씬을 다시 불러와도 유지된다
    public int Day => Data.day;
    public ItemCatalog ItemCatalog => itemCatalog; //아이템 효과 수치. 연결되지 않았으면 null
    public BlockCatalog BlockCatalog => blockCatalog; //광물 가격·아이콘 (획득 팝업 등). 연결되지 않았으면 null
    public MarketEvent TodayMarketEvent { get; private set; } //오늘의 시세 이벤트 (없는 날은 null). 게임 씬이 열릴 때 고른다
    public bool RescuedToday { get; private set; } //오늘 조난해 지상으로 구조되었는가 (광산 재입장 불가). 씬이 열릴 때 false
    public bool IsNight { get; private set; } //취침 후 밤 흐름(암전 → 정산 → 상점 → 저장) 중인가. 조난 구조 중에는 false. 씬이 열릴 때 false

    //디버그 세션: DebugMode를 한 번이라도 켜면 이번 실행이 끝날 때까지 true.
    //이 동안의 자동저장은 save_debug.json에만 일어나고, 지금 슬롯의 세이브 파일은 변경되지 않는다.
    public bool IsDebugSession { get; private set; }

    //시작 화면을 거치지 않고 게임 씬을 바로 실행했는지. true면 DebugMode가 체크박스를 자동으로 켠다.
    public bool StartedWithoutTitle { get; private set; }

    [SerializeField] BlockCatalog blockCatalog;   //정산 시 광물 가격표를 읽는다 (TestBlockCatalog 에셋)
    [SerializeField] ItemCatalog itemCatalog;     //아이템 효과 수치 (ItemCatalog 에셋). 다른 스크립트는 ItemCatalog 프로퍼티로 읽는다
    [SerializeField] MarketEventCatalog marketEventCatalog; //시세 이벤트 목록 + 발생 규칙 (MarketEventCatalog 에셋)
    [SerializeField] string titleSceneName = "StartScene"; //시작 화면 씬 이름 (ReturnToTitle)
    //조난(지하에서 일차 종료) 시 구출비용(G). 순서 = 1층~5층, 일차가 끝난 순간 서 있던 층 기준.
    //층 수보다 짧으면 마지막 값을 쓴다. 소지금이 모자라면 마이너스가 된다
    [SerializeField] int[] rescueCostByFloor = { 5, 15, 30, 50, 75 };
    [SerializeField] float rescueWakeFadeSeconds = 0.5f; //구조 후 지상에서 눈을 뜰 때 검은 화면이 걷히는 시간(초)

    private void Awake()
    {
        // 인스턴스가 비어있다면 할당해주고,
        // 해당 오브젝트를 씬 이동간 파괴하지 않게합니다.
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            //시작 화면을 거치지 않고 게임 씬을 바로 실행하면(에디터 테스트) 디버그 세션으로 시작한다.
            //가장 최근 슬롯의 데이터를 읽기만 하고(슬롯이 없으면 1일차 새 데이터, 슬롯 파일은 만들지 않음) 저장은 save_debug.json에만 된다.
            //시작 화면 씬에 놓인 GameManager는 슬롯을 고르기 전이라 CurrentSlot이 0인 것이 정상이므로 디버그 세션으로 보지 않는다.
            bool inTitleScene = SceneManager.GetActiveScene().name == titleSceneName;
            if (SaveSystem.CurrentSlot <= 0 && !inTitleScene)
            {
                StartedWithoutTitle = true;
                SaveSystem.CurrentSlot = SaveSystem.GetLatestSlotId(); //슬롯이 없으면 0 → Load가 null → 새 데이터
                BeginDebugSession();
            }
            ReloadCurrentSlot();
            if (itemCatalog == null) Debug.LogError("[아이템] GameManager에 ItemCatalog가 연결되지 않았습니다. 아이템 효과가 동작하지 않습니다.");
            if (marketEventCatalog == null) Debug.LogWarning("[시세] GameManager에 MarketEventCatalog가 연결되지 않았습니다. 시세 이벤트가 발생하지 않습니다.");
        }
        // 인스턴스가 이미 할당돼있다면(2개 이상이라면) 파괴합니다.
        // (씬을 다시 불러오면 씬 안에 있는 GameManager가 여기로 들어와 파괴됩니다. 정상입니다.)
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    //일차 종료. 랜턴이 모두 떨어졌을 때와 침대에서 잠들 때 호출된다.
    //지하에서 랜턴이 꺼지면(조난) 하루를 바로 끝내지 않고 구조 → 지상에서 다시 진행한다. 침대에서 자야 하루가 끝난다.
    //lanternOut: 랜턴 소진으로 끝났는지. 랜턴은 광산 안에서만 닳으므로, 랜턴 소진 + 지상 판정 = 지하 상단 몇 줄 이내에서 겨우 귀환한 경우.
    public void EndDay(Zone zoneAtEnd, bool lanternOut = false)
    {
        if (State != GameState.Playing) return; //중복 호출 방지
        State = GameState.Ending;
        if (zoneAtEnd != Zone.Surface) StartCoroutine(RescueRoutine());
        else StartCoroutine(EndDayRoutine(lanternOut));
    }

    //조난 구조: 광물 절반 손실 → 암전(까마귀 없음) → 구조 청구서 팝업(구출비용 + 사라진 광물) → 넘어가기
    //→ 구출비용 지불 → 지상(RescueSpot)으로 이동 → 화면이 밝아지고 다시 조작 가능. 이후 침대에서 자면 평소 일차 종료 흐름.
    IEnumerator RescueRoutine()
    {
        Debug.Log($"[{Day}일차] 지하에서 랜턴 소진 (조난)");

        int cost = GetRescueCost(); //플레이어를 옮기기 전, 랜턴이 꺼진 순간의 층 기준
        List<SettlementLine> lost = Settlement.ApplyRescuePenalty(Data, blockCatalog);

        BlackoutFader fader = FindAnyObjectByType<BlackoutFader>();
        if (fader != null) yield return fader.FadeOut(false);

        //구조 청구서 팝업. 씬에 없거나 연결이 빠져 있으면 팝업 없이 넘어간다.
        RescuePopupUI popup = FindAnyObjectByType<RescuePopupUI>(FindObjectsInactive.Include);
        if (popup != null && popup.IsReady) yield return popup.Show(cost, lost);
        else Debug.LogError("[조난] 구조 청구서 팝업(RescuePopupUI)이 없거나 panel/nextButton이 연결되지 않아 팝업 없이 지상으로 옮깁니다.");

        Settlement.PayRescueCost(Data, cost);
        MoveToRescueSpot();
        RescuedToday = true;

        if (popup != null) popup.Hide();
        if (fader != null) yield return fader.FadeIn(rescueWakeFadeSeconds);

        State = GameState.Playing;
        Debug.Log("[조난] 지상에서 눈을 뜸. 침대에서 자면 하루가 끝납니다.");
    }

    //조난 구조 후 플레이어를 지상으로 옮기고 광산 밖 상태로 바꾼다 (카메라 경계도 지상으로).
    //RescueSpot이 없으면 광산에서 나오는 동굴의 도착 지점을 쓴다.
    void MoveToRescueSpot()
    {
        PlayerManager player = FindAnyObjectByType<PlayerManager>();
        ZoneDetector zone = FindAnyObjectByType<ZoneDetector>();

        Transform target = null;
        RescueSpot spot = FindAnyObjectByType<RescueSpot>();
        if (spot != null) target = spot.transform;
        else
        {
            foreach (CaveEntrance cave in FindObjectsByType<CaveEntrance>(FindObjectsInactive.Exclude))
            {
                if (!cave.EntersMine && cave.Destination != null) { target = cave.Destination; break; }
            }
            Debug.LogWarning($"[조난] 씬에 RescueSpot이 없어 {(target != null ? $"동굴 도착 지점({target.name})" : "현재 위치")}으로 옮깁니다.");
        }

        if (player != null && target != null) player.TeleportTo(target.position);
        if (zone != null) zone.SetInMine(false);
    }

    //일차가 끝난 순간 플레이어가 있는 층의 구출비용. 층을 알 수 없으면 1층 값을 쓴다.
    int GetRescueCost()
    {
        if (rescueCostByFloor == null || rescueCostByFloor.Length == 0)
        {
            Debug.LogWarning("[조난] rescueCostByFloor가 비어 있어 구출비용을 0G로 처리합니다.");
            return 0;
        }

        int floorIndex = 0;
        ZoneDetector zone = FindAnyObjectByType<ZoneDetector>();
        TileBreaker tileBreaker = FindAnyObjectByType<TileBreaker>();
        if (zone != null && tileBreaker != null && tileBreaker.Floor != null)
            floorIndex = tileBreaker.Floor.GetFloorIndex(zone.Depth);
        else
            Debug.LogWarning("[조난] ZoneDetector 또는 TileBreaker(Floor)를 찾지 못해 1층 구출비용을 적용합니다.");

        int cost = rescueCostByFloor[Mathf.Min(floorIndex, rescueCostByFloor.Length - 1)];
        Debug.Log($"[조난] {floorIndex + 1}층 (깊이 {(zone != null ? zone.Depth : -1)}) 구출비용 {cost}G");
        return cost;
    }

    IEnumerator EndDayRoutine(bool escapedNearSurface)
    {
        IsNight = true; //하루(기상~취침) 동안만 쓰는 HUD(GoldDisplay 등)는 이때 숨는다
        Debug.Log($"[{Day}일차 종료]{(RescuedToday ? " (조난 구조된 날)" : "")}{(escapedNearSurface ? " (지하 상단에서 랜턴 소진, 귀환 처리)" : "")}");

        //정산 금액 계산 (밤 흐름: 암전 → 정산 → 상점 → 저장 → 재로드). 획득액으로 까마귀 여부를 정하므로 암전보다 먼저 계산만 한다.
        //조난한 날은 광물이 이미 절반으로 줄었고 구출비용도 이미 빠져 있다 (RescueRoutine).
        SettlementReport report = Settlement.Calculate(Data, blockCatalog, TodayMarketEvent); //오늘 시세 이벤트 광물은 이벤트 가격

        //암전 연출 (애니메이션 + 까마귀). 침대에 눕거나 랜턴이 꺼진 직후 바로 재생한다. 오늘 획득액이 0이면 까마귀 없이 암전만 한다.
        //암전 화면은 씬 재로드 때까지 켜진 채로 남아, 정산·상점 화면의 배경이 된다. 씬에 BlackoutFader가 없으면 건너뛴다.
        BlackoutFader fader = FindAnyObjectByType<BlackoutFader>();
        if (fader != null) yield return fader.FadeOut(report.Total > 0);

        //정산 화면. 씬에 없으면 화면 없이 바로 처리한다.
        SettlementUI settlementUI = FindAnyObjectByType<SettlementUI>(FindObjectsInactive.Include);
        if (settlementUI != null) yield return settlementUI.Show(report, Data.money, escapedNearSurface);
        Settlement.Apply(Data, report);

        //인터넷 상점 (밤 흐름: 정산 → 상점 → 저장). 산 물건은 배송 대기 목록에 들어가 다음 날 시작 때 지급된다.
        //상점 화면이 씬에 없거나 연결이 빠져 있으면 건너뛴다.
        //"저장 중"은 상점 화면에 표시한다. 정산 화면은 넘어가기를 누르면 스스로 닫히므로, 상점이 없으면 "저장 중" 없이 저장한다.
        ISavingIndicator lastScreen = null;
        ShopUI shopUI = FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
        if (shopUI != null && shopUI.IsReady)
        {
            yield return shopUI.Show(Data, itemCatalog);
            lastScreen = shopUI;
        }
        else if (shopUI != null) Debug.LogError("[상점] ShopUI의 panel / nextButton / slotPrefab / content 중 연결되지 않은 것이 있어 상점을 건너뜁니다.");

        //일차 종료 시 자동저장 (침대 취침, 랜턴 소진 모두). 마지막 화면에 "저장 중"을 띄운 채 저장한다.
        Data.day++;
        yield return SaveRoutine(lastScreen);

        //화면(상점·정산 패널·암전)은 끄지 않고 그대로 재로드한다. 씬 재로드가 한 프레임 뒤에 끝나므로,
        //여기서 상점을 끄면 그 한 프레임 동안 뒤에 남은 정산 패널이 비쳐 보인다. 재로드하면 모두 사라진다.
        ReloadScene();
    }

    //저장에 성공할 때까지 반복한다. 실패하면 저장 실패 팝업을 띄우고 다시 시도 버튼을 기다린다.
    //팝업이 씬에 없거나 연결이 빠져 있으면 기다릴 방법이 없어 저장하지 못한 채 넘어간다.
    IEnumerator SaveRoutine(ISavingIndicator savingScreen)
    {
        while (true)
        {
            if (savingScreen != null) yield return savingScreen.ShowSaving();
            bool saved = SaveSystem.Save(Data, IsDebugSession);
            if (savingScreen != null) savingScreen.HideSaving();
            if (saved) yield break;

            SaveFailPopup popup = FindAnyObjectByType<SaveFailPopup>(FindObjectsInactive.Include);
            if (popup == null || !popup.IsReady)
            {
                Debug.LogError("[세이브] 저장 실패 팝업(SaveFailPopup)이 없거나 panel/retryButton이 연결되지 않아, 저장하지 못한 채 진행합니다.");
                yield break;
            }
            yield return popup.WaitForRetry();
        }
    }

    //SaveSystem.CurrentSlot의 세이브를 불러온다. 세이브가 없으면 새 게임 (1일차, 0G, 곡괭이 Lv1).
    //시작 화면에서 슬롯을 고른 뒤, GameManager가 이미 있으면 이것으로 데이터를 바꿔 끼운다.
    public void ReloadCurrentSlot()
    {
        Data = SaveSystem.Load() ?? new PlayerData();
        if (SaveSystem.CurrentSlot > 0) Debug.Log($"[세이브] 플레이 슬롯: {SaveSystem.GetDisplayName(SaveSystem.CurrentSlot, Data.saveName)}");
        else Debug.Log("[세이브] 플레이 슬롯 없음: 1일차 새 데이터로 시작 (디버그 세션)");
    }

    //DebugMode가 켜질 때 호출된다. 지금 메모리에 있는 데이터(마스터에서 불러온 값)를 이어서 쓰되, 이후 저장은 디버그 파일로만 간다.
    public void BeginDebugSession()
    {
        if (IsDebugSession) return;
        IsDebugSession = true;
        Debug.Log("[디버그] 디버그 세션 시작: 이번 실행이 끝날 때까지 저장은 save_debug.json에만 됩니다. 지금 슬롯의 세이브 파일은 변경되지 않습니다.");
    }

    //저장하지 않고 시작 화면으로 돌아간다. (IdleReturnToTitle: 방치 시)
    //GameManager는 씬이 바뀌어도 남으므로, 정산/암전 중이면 일차 종료 코루틴을 멈춰야 한다.
    //멈추지 않으면 정산 화면이 사라진 뒤에도 확인을 영원히 기다리거나, 암전이 끝난 뒤 저장 + 씬 재로드가 일어난다.
    public void ReturnToTitle()
    {
        StopAllCoroutines();
        SetPaused(false); //설정 창에서 나가는 경우 멈춘 시간을 되돌린다
        ReloadCurrentSlot(); //메모리에 쌓인 오늘 광물 등을 버리고 마지막 저장 상태로 되돌린다
        SceneManager.LoadScene(titleSceneName);
    }

    //일시정지 (설정 창이 열고 닫는다). 멈추는 동안 Time.timeScale = 0이라 물리·애니메이션·버프·다이너마이트 대기 시간도 멈춘다.
    //입력과 랜턴은 IsPlaying(= 진행 중 && 일시정지 아님)으로 막는다. 정산·암전 연출은 실제 시간으로 돌므로 그 중에는 멈추지 않는다.
    public void SetPaused(bool paused)
    {
        if (IsPaused == paused) return;
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        Debug.Log(paused ? "[일시정지] 게임 정지" : "[일시정지] 게임 재개");
    }

    //시작 컷신(OpeningCutscene)이 재생 전후로 부른다. 도중에 씬이 바뀌면 OnSceneLoaded가 Playing으로 되돌린다.
    public void BeginCutscene()
    {
        if (State == GameState.Playing) State = GameState.Cutscene;
    }

    public void EndCutscene()
    {
        if (State == GameState.Cutscene) State = GameState.Playing;
    }

    void ReloadScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); //맵/플레이어/랜턴을 새로 시작
    }

    //획득 광물 집계 (MiningController.OnBlockMined 구독)
    void OnBlockMined(Vector3Int cell, BlockType type)
    {
        if (type == BlockType.Soil) return; //흙은 집계 제외
        Data.AddMineral(type);
        Debug.Log($"[획득] {type} +1 (오늘 {Data.GetMineralCount(type)}개)");
    }

    //전날 밤 상점에서 주문한 물건 지급 (게임 씬이 열릴 때. 풍선 배송 연출은 추후).
    //지급은 메모리에서만 일어나고 저장은 이날 밤에 된다. 하루 도중 타이틀로 나가면 저장된 배송 대기 목록이 남아 있어 다음에 다시 지급된다.
    void DeliverOrders()
    {
        if (Data.pendingOrders.Count == 0) return;
        List<ItemStack> delivered = Shop.Deliver(Data);

        //인벤토리 칸은 이 시점보다 먼저(OnEnable) 개수를 읽었으므로 다시 갱신시킨다
        Inventory inventory = FindAnyObjectByType<Inventory>();
        if (inventory == null) return;
        foreach (ItemStack s in delivered)
        {
            if (ItemTable.IsConsumable(s.id)) inventory.NotifyChanged(s.id);
        }
    }

    //씬이 로드될 때마다 호출된다. Awake에서 구독하므로 게임 첫 씬에서도 Start보다 먼저 한 번 호출된다.
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        //새 씬의 MiningController에 연결한다. 이전 씬의 MiningController는 파괴되어 구독이 함께 사라진다
        MiningController mining = FindAnyObjectByType<MiningController>();
        if (mining != null)
        {
            mining.OnBlockMined += OnBlockMined;
            DeliverOrders();
            TodayMarketEvent = MarketEvents.Roll(Data, marketEventCatalog); //발생 기록은 메모리에만 넣고 이날 밤 저장된다
        }
        else TodayMarketEvent = null;

        State = GameState.Playing;
        RescuedToday = false;
        IsNight = false;
        SetPaused(false); //멈춘 채로 씬이 바뀌어도 새 씬은 흐르는 시간으로 시작
        Debug.Log($"[{Day}일차 시작]");
    }
}