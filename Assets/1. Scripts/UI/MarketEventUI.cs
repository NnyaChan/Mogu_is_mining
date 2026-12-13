using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//시세 이벤트 창. 지상의 이벤트 표지판(EventSign)을 상호작용하면 열린다.
//  이벤트 그림(eventImage) + 하단 문구(captionText) + 상승/하락 표시 이미지(priceUpObject / priceDownObject)
//상승/하락은 이벤트 가격과 BlockCatalog의 기본 가격을 비교해 정한다 (같으면 둘 다 끈다).
//열려 있는 동안 게임이 멈춘다 (GameManager.SetPaused). E키(Player/Interact), ESC(Player/Pause), 좌클릭(Player/Mine)으로 닫는다.
//(Canvas 아래 켜져 있는 오브젝트에 붙이고, 창 패널은 평소에 꺼 둔다)
public class MarketEventUI : MonoBehaviour
{
    [SerializeField] GameObject panel;           //창 전체 (뒷 배경 포함, 평소엔 꺼 둠)
    [SerializeField] Image eventImage;           //이벤트 내용 그림
    [SerializeField] TMP_Text captionText;       //하단 문구 (예: "금의 가격이 하락합니다 10G->6G")

    [Header("상승/하락 표시")]
    [SerializeField] GameObject priceUpObject;   //가격 상승 이벤트일 때만 켜는 이미지
    [SerializeField] GameObject priceDownObject; //가격 하락 이벤트일 때만 켜는 이미지

    public bool IsOpen => panel != null && panel.activeSelf;

    //창을 연 키 입력이 같은 프레임에 창을 닫거나, 닫은 키 입력이 창을 다시 열거나 설정 창을 여는 것을 막는다
    static int closedFrame = -1;
    int openedFrame = -1;

    //이번 프레임에 시세 이벤트 창이 닫혔는지 (같은 ESC 입력으로 설정 창이 열리지 않게 SettingsMenu가 확인)
    public static bool ClosedThisFrame => closedFrame == Time.frameCount;

    void Awake()
    {
        if (panel == null) Debug.LogError("[시세] 시세 이벤트 창 panel이 연결되지 않았습니다. 창을 열 수 없습니다.");
        if (priceUpObject == null || priceDownObject == null)
            Debug.LogWarning("[시세] 상승/하락 표시 이미지가 연결되지 않았습니다. 연결되지 않은 쪽은 표시되지 않습니다.");

        if (panel != null) panel.SetActive(false);
    }

    //창이 열린 채로 이 오브젝트가 사라져도(씬 전환) 시간이 멈춘 채 남지 않게
    void OnDestroy()
    {
        if (IsOpen && GameManager.Instance != null) GameManager.Instance.SetPaused(false);
    }

    //이벤트 내용으로 창을 연다. 그림이 비어 있으면 씬에 배치된 그림을 그대로 쓴다.
    public void Open(MarketEvent marketEvent)
    {
        if (marketEvent == null || panel == null || IsOpen) return;
        if (ClosedThisFrame) return; //창을 닫은 E키 입력으로 다시 열리지 않게
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return; //정산·암전 중이나 다른 창(설정)으로 멈춘 중에는 열지 않는다
        if (SaveFailPopup.IsAnyOpen) return;

        if (marketEvent.image != null && eventImage != null) eventImage.sprite = marketEvent.image;
        if (captionText != null) captionText.text = marketEvent.caption;
        ShowPriceDirection(marketEvent, gm.BlockCatalog);

        panel.SetActive(true);
        openedFrame = Time.frameCount;
        gm.SetPaused(true);
        Debug.Log($"[시세] 시세 이벤트 창 열림 ({marketEvent.id})");
    }

    //이벤트 가격이 기본 가격보다 높으면 상승, 낮으면 하락 이미지를 켠다
    void ShowPriceDirection(MarketEvent marketEvent, BlockCatalog catalog)
    {
        bool up = false, down = false;
        if (catalog != null)
        {
            int basePrice = catalog.GetBasePrice(marketEvent.mineral);
            up = marketEvent.eventPrice > basePrice;
            down = marketEvent.eventPrice < basePrice;
        }
        else Debug.LogWarning("[시세] GameManager에 BlockCatalog가 없어 상승/하락을 판단할 수 없습니다.");

        if (priceUpObject != null) priceUpObject.SetActive(up);
        if (priceDownObject != null) priceDownObject.SetActive(down);
    }

    //PlayerInput 이벤트: Player/Interact(E), Player/Pause(ESC), Player/Mine(좌클릭) 모두 여기에 연결한다
    public void OnCloseInput(InputAction.CallbackContext context)
    {
        if (!context.performed || !IsOpen) return;
        if (openedFrame == Time.frameCount) return; //창을 연 E키 입력으로 바로 닫히지 않게
        Close();
    }

    public void Close()
    {
        if (!IsOpen) return;
        panel.SetActive(false);
        closedFrame = Time.frameCount;
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
        Debug.Log("[시세] 시세 이벤트 창 닫힘");
    }
}
