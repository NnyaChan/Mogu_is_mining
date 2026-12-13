using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

//시작 화면(StartScene) 버튼. 이어하기 = 불러오기 화면 열기, 새로하기 = 새 슬롯 만들고 시작, 종료 = 게임 종료.
//각 버튼의 On Click에 OnContinue / OnNewGame / OnQuit을 연결한다.
public class TitleMenu : MonoBehaviour
{
    [SerializeField] SaveSlotList slotList;            //불러오기 화면 (Save tab)
    [SerializeField] SaveNamePopup namePopup;          //새로하기 시 세이브 이름 입력 창 (Save Name Input Field)
    [SerializeField] Button continueButton;            //선택: 연결하면 세이브가 없을 때 이어하기 버튼을 누를 수 없게 한다
    [SerializeField] TMP_Text continueText;            //선택: 이어하기 버튼 글자. 누를 수 없을 때 이 글자만 흐리게 한다
    [SerializeField, Range(0f, 1f)] float disabledAlpha = 0.4f; //이어하기를 누를 수 없을 때 글자 투명도
    [SerializeField] string gameSceneName = "MainScene"; //게임 씬 이름 (Build Profiles의 씬 목록에 있어야 한다)

    bool starting; //씬을 불러오는 중 (버튼 연타 방지)

    void Start()
    {
        if (slotList != null)
        {
            slotList.OnSlotSelected += OnSlotSelected;
            slotList.OnSlotDeleted += OnSlotDeleted;
            slotList.Close();
        }
        else Debug.LogWarning("[시작 화면] 불러오기 화면(SaveSlotList)이 연결되지 않았습니다.");

        if (namePopup != null) namePopup.Close(); //이름 입력 창은 새로하기를 누를 때만 연다

        SetContinueEnabled(SaveSystem.GetSlots().Count > 0);
    }

    void OnDestroy()
    {
        if (slotList != null)
        {
            slotList.OnSlotSelected -= OnSlotSelected;
            slotList.OnSlotDeleted -= OnSlotDeleted;
        }
    }

    //세이브를 다 지우면 이어하기 버튼을 누를 수 없게 한다 (목록 창은 열린 채로 둔다)
    void OnSlotDeleted(int remaining)
    {
        SetContinueEnabled(remaining > 0);
    }

    //이어하기 버튼을 켜고 끈다. 꺼지면 버튼 글자(continueText)의 알파를 낮춰 누를 수 없음을 보여 준다.
    void SetContinueEnabled(bool enabled)
    {
        if (continueButton != null) continueButton.interactable = enabled;
        if (continueText != null) continueText.alpha = enabled ? 1f : disabledAlpha;
    }

    //이어하기: 저장된 슬롯 목록을 연다
    public void OnContinue()
    {
        if (starting || slotList == null) return;
        if (namePopup != null) namePopup.Close();
        slotList.Open();
    }

    //새로하기: 이름 입력 창을 띄우고, 확인하면 그 이름으로 새 슬롯을 만들어 1일차부터 시작한다.
    //입력 창이 연결되지 않았으면 기본 이름(파일N)으로 바로 시작한다.
    public void OnNewGame()
    {
        if (starting) return;
        if (namePopup == null)
        {
            CreateSlotAndStart("");
            return;
        }
        if (slotList != null) slotList.Close();
        namePopup.Open(CreateSlotAndStart);
    }

    void CreateSlotAndStart(string saveName)
    {
        if (starting) return;
        StartCoroutine(CreateSlotRoutine(saveName));
    }

    //새 슬롯 저장에 실패하면 저장 실패 팝업(씬에서 찾음)을 띄우고, 다시 시도로 성공할 때까지 반복한다.
    //팝업이 없거나 연결이 빠져 있으면 게임을 시작하지 않고 시작 화면에 남는다.
    IEnumerator CreateSlotRoutine(string saveName)
    {
        starting = true; //다시 시도를 기다리는 동안 다른 버튼으로 시작하지 않게
        while (SaveSystem.CreateSlot(saveName) == null) //이름 정리(공백 제거, 비면 기본 이름)는 SaveSystem이 한다
        {
            SaveFailPopup popup = FindAnyObjectByType<SaveFailPopup>(FindObjectsInactive.Include);
            if (popup == null || !popup.IsReady)
            {
                Debug.LogError("[시작 화면] 저장 실패 팝업(SaveFailPopup)이 없거나 panel/retryButton이 연결되지 않아 게임을 시작하지 않습니다.");
                starting = false;
                yield break;
            }
            yield return popup.WaitForRetry();
        }
        StartGame(true);
    }

    public void OnQuit()
    {
        Debug.Log("[시작 화면] 게임 종료");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnSlotSelected(int slotId)
    {
        if (starting) return;
        SaveSystem.CurrentSlot = slotId;
        StartGame(false);
    }

    //isNewGame: 새로하기로 만든 파일이면 true. 게임 씬에서 시작 컷신을 재생한다
    void StartGame(bool isNewGame)
    {
        starting = true;
        OpeningCutscene.Requested = isNewGame;
        //게임 씬에서 돌아온 경우 GameManager가 남아 있으므로 고른 슬롯의 데이터로 바꿔 끼운다.
        //처음 시작이면 게임 씬의 GameManager가 Awake에서 CurrentSlot을 불러온다.
        if (GameManager.Instance != null) GameManager.Instance.ReloadCurrentSlot();

        Debug.Log($"[시작 화면] 슬롯 {SaveSystem.CurrentSlot}로 게임 시작");
        SceneManager.LoadScene(gameSceneName);
    }
}
