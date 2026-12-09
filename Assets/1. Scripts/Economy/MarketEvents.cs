using System.Collections.Generic;
using UnityEngine;

//그날의 시세 이벤트를 고른다 (05_Economy.md).
//  firstEventDay(4일차) 전: 없음
//  firstEventDay: 확정 발생, 전체 중 하나
//  ~ noRepeatUntilDay(20일차): dailyChance(1/4) 확률, 아직 나오지 않은 이벤트 중 하나
//  그 이후: dailyChance 확률, 전체 중 하나 (중복 가능)
//  공통: 최근 limitWindowDays(10)일(오늘 포함) 동안 이미 maxEventsInWindow(3)번 발생했으면 없음
//결과는 슬롯별 시드 + 일차로 정해진다. 하루 도중 타이틀로 나갔다 다시 들어와도 같은 날은 같은 결과가 나온다.
public static class MarketEvents
{
    //오늘(data.day) 이벤트를 고르고 발생 기록에 넣는다. 없으면 null.
    //이미 오늘 기록이 있으면(같은 날 씬을 다시 연 경우) 그 이벤트를 돌려준다.
    public static MarketEvent Roll(PlayerData data, MarketEventCatalog catalog)
    {
        if (catalog == null || catalog.events == null || catalog.events.Length == 0) return null;
        int day = data.day;

        MarketEventRecord existing = data.marketEventHistory.Find(r => r.day == day);
        if (existing != null) return catalog.Find(existing.id);

        if (day < catalog.firstEventDay) return null;

        //최근 10일(오늘 포함) 발생 횟수 제한
        int recent = data.marketEventHistory.FindAll(r => r.day > day - catalog.limitWindowDays && r.day < day).Count;
        if (recent >= catalog.maxEventsInWindow)
        {
            Debug.Log($"[시세] {day}일차: 최근 {catalog.limitWindowDays}일 동안 {recent}번 발생해 이벤트 없음");
            return null;
        }

        System.Random rng = new System.Random(unchecked(data.marketSeed * 397 + day));
        bool guaranteed = day == catalog.firstEventDay;
        if (!guaranteed && rng.NextDouble() >= catalog.dailyChance)
        {
            Debug.Log($"[시세] {day}일차: 이벤트 없음");
            return null;
        }

        //후보: 20일차까지는 아직 나오지 않은 이벤트만
        List<MarketEvent> pool = new List<MarketEvent>();
        foreach (MarketEvent e in catalog.events)
        {
            if (e == null || string.IsNullOrEmpty(e.id)) continue;
            if (day <= catalog.noRepeatUntilDay && data.marketEventHistory.Exists(r => r.id == e.id)) continue;
            pool.Add(e);
        }
        if (pool.Count == 0)
        {
            Debug.Log($"[시세] {day}일차: 남은 이벤트가 없어 이벤트 없음");
            return null;
        }

        MarketEvent picked = pool[rng.Next(pool.Count)];
        data.marketEventHistory.Add(new MarketEventRecord { day = day, id = picked.id });
        Debug.Log($"[시세] {day}일차 이벤트: {picked.id} ({BlockCatalog.GetDisplayName(picked.mineral)} {picked.eventPrice}G)");
        return picked;
    }
}
