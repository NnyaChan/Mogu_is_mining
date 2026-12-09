using System;
using UnityEngine;

//시세 이벤트 한 개. 발생한 날 하루 동안 해당 광물의 판매 가격이 eventPrice로 바뀐다.
[Serializable]
public class MarketEvent
{
    [Tooltip("이벤트 ID. 한 번 정하면 바꾸지 않는다 (발생 기록이 세이브에 저장됨)")]
    public string id;
    [Tooltip("이벤트 내용 (기획 참고용 메모. 화면에는 그림으로 보여준다)")]
    public string content;
    [Tooltip("시세 이벤트 창에 보여줄 이벤트 내용 그림")]
    public Sprite image;
    [Tooltip("가격이 바뀌는 광물")]
    public BlockType mineral;
    [Tooltip("이벤트가 발생한 날의 판매 가격(G). 고정값")]
    [Min(0)] public int eventPrice;
    [Tooltip("창 하단 문구")]
    [TextArea] public string caption;
    [Tooltip("창에 보여줄 이벤트 결과")]
    [TextArea] public string result;
}

//시세 이벤트 목록 + 발생 규칙 (05_Economy.md). 값은 인스펙터에서 관리한다.
//GameManager가 참조를 들고 있고, 하루가 시작될 때 MarketEvents.Roll로 그날 이벤트를 고른다.
[CreateAssetMenu(fileName = "MarketEventCatalog", menuName = "MyGame/Market Event Catalog")]
public class MarketEventCatalog : ScriptableObject
{
    [Header("발생 규칙")]
    [Tooltip("이 일차 전에는 이벤트가 발생하지 않는다. 이 일차에는 확정으로 발생한다")]
    [Min(1)] public int firstEventDay = 4;
    [Tooltip("첫 이벤트 다음 날부터 매일 이벤트가 발생할 확률 (0~1)")]
    [Range(0f, 1f)] public float dailyChance = 0.25f;
    [Tooltip("이 일차까지는 이미 나온 이벤트가 다시 나오지 않는다. 다음 날부터는 8개 중에서 중복 허용")]
    [Min(1)] public int noRepeatUntilDay = 20;
    [Tooltip("최근 며칠 동안의 발생 횟수를 제한할지 (오늘 포함)")]
    [Min(1)] public int limitWindowDays = 10;
    [Tooltip("최근 limitWindowDays일 동안 발생할 수 있는 최대 이벤트 수")]
    [Min(1)] public int maxEventsInWindow = 3;

    [Header("이벤트 목록")]
    public MarketEvent[] events =
    {
        new MarketEvent { id = "Gold_Event_0", content = "새로운 금광이 생겼다!",
            mineral = BlockType.Gold, eventPrice = 6, caption = "금의 가격이 하락합니다\n10G->6G", result = "금가격 10->6" },
        new MarketEvent { id = "Gold_Event_1", content = "새로운 유행 오닉스 코어, 시크한 블랙의 매력 급부상",
            mineral = BlockType.Obsidian, eventPrice = 20, caption = "흑요석의 가격이 상승합니다\n15G->20G", result = "흑요석가격 15->20" },
        new MarketEvent { id = "Gold_Event_2", content = "S국 사파이어 광산이 폐광했다",
            mineral = BlockType.Sapphire, eventPrice = 40, caption = "사파이어의 가격이 상승합니다\n20G->40G", result = "사파이어가격 20->40" },
        new MarketEvent { id = "Gold_Event_3", content = "D사의 새로운 에메랄드 주얼리 라인 런칭",
            mineral = BlockType.Emerald, eventPrice = 50, caption = "에메랄드의 가격이 상승합니다\n25G->50G", result = "에메랄드가격 25->50" },
        new MarketEvent { id = "Gold_Event_4", content = "G가수 뮤비 속 10억골드 반지의 정체는?",
            mineral = BlockType.Ruby, eventPrice = 80, caption = "루비의 가격이 상승합니다\n50G->80G", result = "루비가격 50->80" },
        new MarketEvent { id = "Gold_Event_5", content = "영원한 사랑의 상징, 새로운 다이아 반지 라인 런칭",
            mineral = BlockType.Diamond, eventPrice = 150, caption = "다이아의 가격이 상승합니다\n100G->150G", result = "다이아가격 100->150" },
        new MarketEvent { id = "Gold_Event_6", content = "XX연구소 천연과 구별 불가능한 랩다이아 개발성공",
            mineral = BlockType.Diamond, eventPrice = 70, caption = "다이아의 가격이 하락합니다\n100G->70G", result = "다이아가격 100->70" },
        new MarketEvent { id = "Gold_Event_7", content = "이제 붉은 보석은 루비가 아닌 스피넬이 인기!",
            mineral = BlockType.Ruby, eventPrice = 30, caption = "루비의 가격이 하락합니다\n50G->30G", result = "루비가격 50->30" },
    };

    public MarketEvent Find(string id)
    {
        if (events == null || string.IsNullOrEmpty(id)) return null;
        return Array.Find(events, e => e != null && e.id == id);
    }
}
