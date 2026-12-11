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
    //조난 패널티: 오늘 획득한 광물을 종류별로 절반만 남긴다 (내림. 예: 3개 → 1개). 조난 직후 호출한다.
    //반환: 사라진 광물 목록 (한 줄 = 한 종류, count = 사라진 개수, BlockType 순서). 구조 청구서 팝업에 표시한다.
    public static List<SettlementLine> ApplyRescuePenalty(PlayerData data, BlockCatalog catalog)
    {
        List<SettlementLine> lost = new List<SettlementLine>();
        foreach (ItemStack stack in data.todayMinerals)
        {
            int before = stack.count;
            stack.count /= 2;
            Debug.Log($"[조난] {stack.id} {before}개 → {stack.count}개");

            int lostCount = before - stack.count;
            if (lostCount <= 0 || !Enum.TryParse(stack.id, out BlockType type) || type == BlockType.Soil) continue;
            lost.Add(new SettlementLine
            {
                type = type,
                count = lostCount,
                unitPrice = catalog != null ? catalog.GetBasePrice(type) : 0,
                icon = catalog != null ? catalog.GetIcon(type) : null,
            });
        }
        data.todayMinerals.RemoveAll(s => s.count <= 0);
        lost.Sort((a, b) => a.type.CompareTo(b.type));
        return lost;
    }

    //조난 구출비용을 소지금에서 바로 뺀다 (구조 청구서 팝업을 넘긴 뒤). 소지금은 마이너스가 될 수 있다.
    public static void PayRescueCost(PlayerData data, int cost)
    {
        int before = data.money;
        data.money -= cost;
        Debug.Log($"[조난] 구출비용 -{cost}G / 소지금 {before}G → {data.money}G");
    }

    //marketEvent: 오늘의 시세 이벤트 (없으면 null). 해당 광물은 기본 가격 대신 이벤트 가격으로 계산한다
    public static SettlementReport Calculate(PlayerData data, BlockCatalog catalog, MarketEvent marketEvent = null)
    {
        SettlementReport report = new SettlementReport();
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

    //소지금에 합계를 더하고 오늘의 광물 목록을 비운다. (조난 구출비용은 정산 전에 PayRescueCost로 이미 빠져 있다)
    public static void Apply(PlayerData data, SettlementReport report)
    {
        int before = data.money;
        data.money += report.Total;
        data.ClearMinerals();

        foreach (SettlementLine line in report.lines)
        {
            Debug.Log($"[정산] {BlockCatalog.GetDisplayName(line.type)} x{line.count} × {line.unitPrice}G = {line.Subtotal}G");
        }
        Debug.Log($"[정산] 합계 {report.Total}G / 소지금 {before}G → {data.money}G");
    }
}
