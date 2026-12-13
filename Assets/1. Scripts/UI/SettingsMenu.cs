using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//설정 창 (게임 씬). 열려 있는 동안 게임이 멈춘다 (GameManager.SetPaused).
//  배경음/효과음 슬라이더 → AudioManager.BgmVolume / SfxVolume (기기 설정이라 PlayerPrefs에 저장, 세이브 슬롯과 무관)
//  계속하기               → 창을 닫고 게임 재개
//  메인화면으로           → "저장되지 않는다" 안내 창
//      ├ 메인화면으로     → 저장하지 않고 시작 화면으로 (GameManager.ReturnToTitle: 오늘 진행은 버리고 마지막 저장 상태로)
//      └ 게임으로 돌아가기 → 안내 창만 닫고 설정 창으로 돌아간다
//    (안내 창이 연결되지 않았으면 안내 없이 바로 시작 화면으로)
//임시 키: ESC(PlayerInput 이벤트 Player/Pause → TogglePause)로 열고 닫는다. 안내 창이 떠 있을 때 ESC를 누르면 모두 닫고 게임으로 돌아간다.
//시작 컷신 재생 중에도 열 수 있다 (열려 있는 동안 컷신·암전도 멈춘다. CutscenePlayer 참고).
//일차 종료 연출(정산·상점·암전) 중이나 저장 실패 팝업이 떠 있을 때는 열리지 않는다.
//(Canvas 아래 켜져 있는 오브젝트에 붙이고, 창 패널은 평소에 꺼 둔다)
public class SettingsMenu : MonoBehaviour
{
    [Header("설정 창")]
    [SerializeField] GameObject panel;          //설정 창 전체 (뒷 배경 포함, 평소엔 꺼 둠)
    [SerializeField] Slider bgmSlider;          //배경음 크기 (Min 0, Max 1)
    [SerializeField] Slider sfxSlider;          //효과음 크기 (Min 0, Max 1)
    [SerializeField] Button continueButton;     //계속하기
    [SerializeField] Button titleButton;        //메인화면으로 (안내 창을 띄운다)

    [Header("메인화면 이동 안내 창 (저장 안 됨)")]
    [SerializeField] GameObject titleConfirmPanel;   //안내 창 전체 (뒷 배경 + 문구 TMP + 버튼 2개, 평소엔 꺼 둠). 문구는 씬의 TMP에 직접 적는다
    [SerializeField] Button titleConfirmButton;      //메인화면으로 (저장하지 않고 이동)
    [SerializeField] Button backToGameButton;        //게임으로 돌아가기

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (panel == null) Debug.LogError("[설정] 설정 창 panel이 연결되지 않았습니다. 설정 창을 열 수 없습니다.");
        if (titleConfirmPanel == null) Debug.LogWarning("[설정] 메인화면 안내 창이 연결되지 않았습니다. 메인화면으로 버튼을 누르면 안내 없이 바로 이동합니다.");

        if (bgmSlider != null) bgmSlider.onValueChanged.AddListener(OnBgmChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        if (continueButton != null) continueButton.onClick.AddListener(Close);
        if (titleButton != null) titleButton.onClick.AddListener(OpenTitleConfirm);
        if (titleConfirmButton != null) titleConfirmButton.onClick.AddListener(GoToTitle);
        if (backToGameButton != null) backToGameButton.onClick.AddListener(CloseTitleConfirm);

        if (panel != null) panel.SetActive(false);
        if (titleConfirmPanel != null) titleConfirmPanel.SetActive(false);
    }

    //창이 열린 채로 이 오브젝트가 사라져도(씬 전환) 시간이 멈춘 채 남지 않게
    void OnDestroy()
    {
        if (IsOpen && GameManager.Instance != null) GameManager.Instance.SetPaused(false);
    }

    //PlayerInput 이벤트: Player/Pause (임시 키 ESC)
    public void TogglePause(InputAction.CallbackContext context)
    {
        if (!context.performed) return;
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (panel == null || IsOpen) return;
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        if (gm.State != GameState.Playing && gm.State != GameState.Cutscene) return; //정산·상점·암전 중에는 열지 않는다 (시작 컷신 중에는 연다)
        if (gm.IsPaused) return; //다른 창(시세 이벤트 창 등)이 게임을 멈춘 중에는 열지 않는다 (닫을 때 멈춤이 먼저 풀리는 것 방지)
        if (MarketEventUI.ClosedThisFrame) return; //시세 이벤트 창을 닫은 ESC 입력으로 설정 창이 바로 열리지 않게
        if (SaveFailPopup.IsAnyOpen) return;

        //지금 크기를 슬라이더에 표시 (값 변경 이벤트는 보내지 않는다)
        AudioManager sound = AudioManager.Instance;
        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(sound != null ? sound.BgmVolume : 1f);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sound != null ? sound.SfxVolume : 1f);

        if (titleConfirmPanel != null) titleConfirmPanel.SetActive(false);
        panel.SetActive(true);
        gm.SetPaused(true);
        Debug.Log("[설정] 설정 창 열림");
    }

    //계속하기 / ESC: 모든 창을 닫고 게임 재개
    public void Close()
    {
        if (titleConfirmPanel != null) titleConfirmPanel.SetActive(false);
        if (panel != null) panel.SetActive(false);
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
        Debug.Log("[설정] 설정 창 닫힘");
    }

    //안내 창이 연결되지 않았으면 안내 없이 바로 시작 화면으로 간다
    void OpenTitleConfirm()
    {
        if (titleConfirmPanel != null) titleConfirmPanel.SetActive(true);
        else GoToTitle();
    }

    //게임으로 돌아가기: 안내 창만 닫는다 (설정 창은 열린 채, 게임은 계속 멈춘 상태)
    void CloseTitleConfirm()
    {
        if (titleConfirmPanel != null) titleConfirmPanel.SetActive(false);
    }

    //저장하지 않고 시작 화면으로. ReturnToTitle이 일시정지를 풀고 마지막 저장 상태로 되돌린다
    void GoToTitle()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        Debug.Log("[설정] 메인화면으로 이동 (오늘 진행은 저장하지 않음)");
        gm.ReturnToTitle();
    }

    void OnBgmChanged(float value)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.BgmVolume = value;
    }

    void OnSfxChanged(float value)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SfxVolume = value;
    }
}
