using System;
using UnityEngine;
using UnityEngine.Tilemaps;

//시세 이벤트 표지판. 상호작용하면 시세 이벤트 창(MarketEventUI)을 띄운다.
//오늘 시세 이벤트(GameManager.TodayMarketEvent)가 없는 날은 아무 반응이 없다.
//표지판 그림(타일)도 그날 이벤트 여부에 따라 바꾼다: 씬이 열릴 때 signTilemap에서 이벤트 없음 ↔ 있음 타일을 서로 교체.
public class EventSign : Interactable
{
    //표지판 타일 한 쌍. 표지판이 여러 칸으로 되어 있으면 칸마다 한 쌍씩 넣는다.
    [Serializable]
    struct SignTilePair
    {
        public TileBase noEventTile; //이벤트가 없는 날의 타일
        public TileBase eventTile;   //이벤트가 있는 날의 타일
    }

    [Header("표지판 타일 바리에이션")]
    [SerializeField] Tilemap signTilemap;         //표지판 타일이 깔린 타일맵
    [SerializeField] SignTilePair[] signTiles;    //이벤트 없음/있음 타일 쌍

    MarketEventUI eventUI;

    void Awake()
    {
        eventUI = FindAnyObjectByType<MarketEventUI>();
        if (eventUI == null) Debug.LogWarning("[상호작용] MarketEventUI가 씬에 없어 시세 이벤트 창을 띄울 수 없습니다.");
    }

    //오늘 이벤트는 GameManager.OnSceneLoaded(Start보다 먼저)에서 정해지므로 Start에서 타일을 바꾼다
    void Start()
    {
        ApplySignTiles();
    }

    //씬에 어느 쪽 타일로 칠해 두었든 오늘 상태에 맞는 타일로 맞춘다
    void ApplySignTiles()
    {
        if (signTilemap == null || signTiles == null || signTiles.Length == 0)
        {
            Debug.LogWarning("[시세] 표지판 타일맵 또는 타일 쌍이 연결되지 않아 표지판 그림을 바꾸지 않습니다.");
            return;
        }

        bool hasEvent = GameManager.Instance != null && GameManager.Instance.TodayMarketEvent != null;
        foreach (SignTilePair pair in signTiles)
        {
            if (pair.noEventTile == null || pair.eventTile == null) continue;
            if (hasEvent) signTilemap.SwapTile(pair.noEventTile, pair.eventTile);
            else signTilemap.SwapTile(pair.eventTile, pair.noEventTile);
        }
        Debug.Log($"[시세] 표지판 타일: {(hasEvent ? "이벤트 있음" : "이벤트 없음")}");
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

        eventUI.Open(today);
        Debug.Log($"[상호작용] {name} → 시세 이벤트 창 ({today.id})");
    }
}
