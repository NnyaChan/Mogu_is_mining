using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState
{
    Playing, //채굴 진행 중
    Ending   //일차 종료 연출 중 (입력/랜턴 정지)
}

[DefaultExecutionOrder(-100)] //다른 스크립트가 PlayerData를 읽기 전에 세이브를 먼저 불러온다
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; } //싱글톤 사용으로 접근성 높임

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;
    public PlayerData Data { get; private set; } //세이브 대상 플레이어 데이터. 씬을 다시 불러와도 유지된다
    public int Day => Data.day;

    //디버그 세션: DebugMode를 한 번이라도 켜면 이번 실행이 끝날 때까지 true.
    //이 동안의 저장/불러오기/초기화는 전부 save_debug.json에서만 일어나고, 지금 슬롯의 세이브 파일은 변경되지 않는다.
    public bool IsDebugSession { get; private set; }

    [SerializeField] float blackoutSeconds = 1f; //암전 시간
    [SerializeField] BlockCatalog blockCatalog;   //정산 시 광물 가격표를 읽는다 (TestBlockCatalog 에셋)
    [SerializeField] bool debugSaveKeys = true;  //임시 테스트 키: F5 저장 / F9 불러오기 / F12 초기화 (나중에 설정키로 대체)
    [SerializeField] string titleSceneName = "StartScene"; //시작 화면 씬 이름 (ReturnToTitle)

    private void Awake()
    {
        // 인스턴스가 비어있다면 할당해주고,
        // 해당 오브젝트를 씬 이동간 파괴하지 않게합니다.
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            //시작 화면을 거치지 않고 게임 씬을 바로 실행하면(에디터 테스트) 가장 최근 슬롯을 쓴다. 슬롯이 없으면 새 슬롯 번호.
            if (SaveSystem.CurrentSlot <= 0)
            {
                int latest = SaveSystem.GetLatestSlotId();
                SaveSystem.CurrentSlot = latest > 0 ? latest : SaveSystem.NextSlotId();
            }
            ReloadCurrentSlot();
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
    public void EndDay(Zone zoneAtEnd)
    {
        if (State != GameState.Playing) return; //중복 호출 방지
        State = GameState.Ending;
        StartCoroutine(EndDayRoutine(zoneAtEnd));
    }

    IEnumerator EndDayRoutine(Zone zoneAtEnd)
    {
        string result = (zoneAtEnd == Zone.Surface) ? "지상(귀환 성공)" : "지하(조난)";
        Debug.Log($"[{Day}일차 종료] 종료 시점 상태: {result}");

        //정산 (밤 흐름: 정산 → 잠자기). 정산 화면이 씬에 없으면 화면 없이 바로 처리한다.
        SettlementReport report = Settlement.Calculate(Data, blockCatalog);
        SettlementUI settlementUI = FindAnyObjectByType<SettlementUI>(FindObjectsInactive.Include);
        if (settlementUI != null) yield return settlementUI.Show(report, Data.money);
        Settlement.Apply(Data, report);

        //암전 연출. 씬에 BlackoutFader가 없으면 시간만 기다린다.
        BlackoutFader fader = FindAnyObjectByType<BlackoutFader>();
        if (fader != null) yield return fader.FadeOut(blackoutSeconds);
        else yield return new WaitForSecondsRealtime(blackoutSeconds);

        Data.day++;
        SaveSystem.Save(Data, IsDebugSession); //일차 종료 시 자동저장 (침대 취침, 랜턴 소진 모두)
        ReloadScene();
    }

    //SaveSystem.CurrentSlot의 세이브를 불러온다. 세이브가 없으면 새 게임 (1일차, 0G, 곡괭이 Lv1).
    //시작 화면에서 슬롯을 고른 뒤, GameManager가 이미 있으면 이것으로 데이터를 바꿔 끼운다.
    public void ReloadCurrentSlot()
    {
        Data = SaveSystem.Load() ?? new PlayerData();
        Debug.Log($"[세이브] 플레이 슬롯: {SaveSystem.GetDisplayName(SaveSystem.CurrentSlot, Data.saveName)}");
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
        ReloadCurrentSlot(); //메모리에 쌓인 오늘 광물 등을 버리고 마지막 저장 상태로 되돌린다
        SceneManager.LoadScene(titleSceneName);
    }

    void ReloadScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); //맵/플레이어/랜턴을 새로 시작
    }

    //임시 테스트 키. 일차 종료 연출 중에는 동작하지 않는다.
    void Update()
    {
        if (!debugSaveKeys || Instance != this || !IsPlaying || Keyboard.current == null) return;

        if (Keyboard.current.f5Key.wasPressedThisFrame)
        {
            SaveSystem.Save(Data, IsDebugSession);
        }
        else if (Keyboard.current.f9Key.wasPressedThisFrame)
        {
            //디버그 세션에서 디버그 파일이 아직 없으면 지금 슬롯의 세이브에서 시작한다 (읽기만 함)
            Data = SaveSystem.Load(IsDebugSession)
                ?? (IsDebugSession ? SaveSystem.Load() : null)
                ?? new PlayerData();
            ReloadScene();
        }
        else if (Keyboard.current.f12Key.wasPressedThisFrame)
        {
            SaveSystem.Delete(IsDebugSession); //디버그 세션이면 디버그 파일만 지운다
            Data = new PlayerData { saveName = Data.saveName }; //슬롯 이름은 유지
            ReloadScene();
        }
    }

    //획득 광물 집계 (MiningController.OnBlockMined 구독)
    void OnBlockMined(Vector3Int cell, BlockType type)
    {
        if (type == BlockType.Soil) return; //흙은 집계 제외
        Data.AddMineral(type);
        Debug.Log($"[획득] {type} +1 (오늘 {Data.GetMineralCount(type)}개)");
    }

    //씬이 로드될 때마다 호출된다. Awake에서 구독하므로 게임 첫 씬에서도 Start보다 먼저 한 번 호출된다.
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        //새 씬의 MiningController에 연결한다. 이전 씬의 MiningController는 파괴되어 구독이 함께 사라진다
        MiningController mining = FindAnyObjectByType<MiningController>();
        if (mining != null) mining.OnBlockMined += OnBlockMined;

        State = GameState.Playing;
        Debug.Log($"[{Day}일차 시작]");
    }
}