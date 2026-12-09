using System;
using System.Collections.Generic;
using UnityEngine;

//정산 내역 한 줄 (광물 한 종류)
public class SettlementLine
{
    public BlockType type;
    public int count;
    public int unitPrice;
    public Sprite icon; //정산 화면 표시용 (BlockCatalog의 광물 아이콘. 없으면 null)
    public int Subtotal => count * unitPrice;
}

public class SettlementReport
{
    public List<SettlementLine> lines = new List<SettlementLine>();
    public int rescueCost; //조난 구출비용 (조난이 아니면 0)
    public int NetChange => Total - rescueCost; //소지금 변화량 (마이너스 가능)
    public int Total
    {
        get
        {
            int sum = 0;
            foreach (SettlementLine line in lines) sum += line.Subtotal;
            return sum;
        }
    }
}

//오늘 획득한 광물을 금액으로 정산한다. 계산(Calculate)과 반영(Apply)을 분리해 화면에 먼저 보여줄 수 있다.
//광물 가격은 BlockCatalog의 가격표를 읽는다.
public static class Settlement
{
    //조난 패널티: 오늘 획득한 광물을 종류별로 절반만 남긴다 (내림. 예: 3개 → 1개). 정산(Calculate) 전에 호출한다.
    public static void ApplyRescuePenalty(PlayerData data)
    {
        foreach (ItemStack stack in data.todayMinerals)
        {
            int before = stack.count;
            stack.count /= 2;
            Debug.Log($"[조난] {stack.id} {before}개 → {stack.count}개");
        }
        data.todayMinerals.RemoveAll(s => s.count <= 0);
    }

    //rescueCost: 조난 구출비용 (조난이 아니면 0)
    //marketEvent: 오늘의 시세 이벤트 (없으면 null). 해당 광물은 기본 가격 대신 이벤트 가격으로 계산한다
    public static SettlementReport Calculate(PlayerData data, BlockCatalog catalog, int rescueCost = 0, MarketEvent marketEvent = null)
    {
        SettlementReport report = new SettlementReport { rescueCost = rescueCost };
        if (catalog == null) Debug.LogError("[정산] BlockCatalog가 연결되지 않아 모든 광물이 0G로 계산됩니다. GameManager 인스펙터를 확인하세요.");
        foreach (ItemStack stack in data.todayMinerals)
        {
            if (!Enum.TryParse(stack.id, out BlockType type) || type == BlockType.Soil) continue;
            report.lines.Add(new SettlementLine
            {
                type = type,
                count = stack.count,
                unitPrice = (marketEvent != null && marketEvent.mineral == type) ? marketEvent.eventPrice
                          : catalog != null ? catalog.GetBasePrice(type) : 0,
                icon = catalog != null ? catalog.GetIcon(type) : null,
            });
        }
        report.lines.Sort((a, b) => a.type.CompareTo(b.type)); //BlockType 순서(흔한 광물 → 희귀 광물)
        return report;
    }

    //소지금에 합계를 더하고(조난이면 구출비용을 빼고) 오늘의 광물 목록을 비운다. 소지금은 마이너스가 될 수 있다.
    public static void Apply(PlayerData data, SettlementReport report)
    {
        int before = data.money;
        data.money += report.NetChange;
        data.ClearMinerals();

        foreach (SettlementLine line in report.lines)
        {
            Debug.Log($"[정산] {BlockCatalog.GetDisplayName(line.type)} x{line.count} × {line.unitPrice}G = {line.Subtotal}G");
        }
        if (report.rescueCost > 0) Debug.Log($"[정산] 구출비용 -{report.rescueCost}G");
        Debug.Log($"[정산] 합계 {report.Total}G / 소지금 {before}G → {data.money}G");
    }
}
