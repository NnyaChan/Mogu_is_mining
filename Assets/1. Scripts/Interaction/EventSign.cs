using UnityEngine;

//시세 이벤트 표지판. 상호작용하면 시세 이벤트 창(MarketEventUI)을 띄운다.
//오늘 시세 이벤트(GameManager.TodayMarketEvent)가 없는 날은 아무 반응이 없다.
public class EventSign : Interactable
{
    MarketEventUI eventUI;

    void Awake()
    {
        eventUI = FindAnyObjectByType<MarketEventUI>();
        if (eventUI == null) Debug.LogWarning("[상호작용] MarketEventUI가 씬에 없어 시세 이벤트 창을 띄울 수 없습니다.");
    }

    //이벤트가 없는 날은 E키 안내도 띄우지 않는다
    public override bool CanInteract => GameManager.Instance != null && GameManager.Instance.TodayMarketEvent != null;

    public override void Interact(PlayerManager player)
    {
        if (eventUI == null || GameManager.Instance == null) return;

        MarketEvent today = GameManager.Instance.TodayMarketEvent;
        if (today == null)
        {
            Debug.Log($"[상호작용] {name}: 오늘은 시세 이벤트가 없습니다.");
            return;
        }

        eventUI.Open(today.image, today.caption);
        Debug.Log($"[상호작용] {name} → 시세 이벤트 창 ({today.id})");
    }
}
