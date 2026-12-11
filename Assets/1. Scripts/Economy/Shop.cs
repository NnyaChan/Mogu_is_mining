using System.Collections.Generic;
using UnityEngine;

//상점 품목의 지금 상태 (화면의 줄 표시·구매 버튼에 쓴다)
public enum ShopState
{
    Buyable,        //살 수 있음
    NotEnoughMoney, //소지금 < 가격
    NotNextLevel,   //곡괭이·클로: 바로 다음 단계가 아님 (앞 단계부터 순서대로 사야 함). 화면에 줄을 숨긴다
    SoldOut,        //엔딩 아이템: 이미 사서 엔딩을 봄. 화면에 줄을 숨긴다
    Unknown,        //ItemTable에 없는 ID
}

//인터넷 상점 계산 (05_Economy.md). 화면 없이 PlayerData만 다룬다. 화면은 ShopUI.
//- 한 번에 1개씩 구매. 소지금 이하의 가격만 구매 가능. 최대 보유량 없음
//- 곡괭이·클로는 한밤에 여러 단계를 살 수 있지만 앞 단계부터 순서대로 (가진 단계 + 주문한 단계의 다음 단계만)
//- 산 물건은 배송 대기 목록(PlayerData.pendingOrders)에 들어가고 다음 날 시작 때 Deliver로 지급된다
//- 엔딩 아이템(운석 파괴)은 예외: 배송 없이 PlayerData.endingSeen을 켜고, 컷신은 ShopUI가 바로 재생한다. 한 번만 살 수 있다
public static class Shop
{
    //다음에 살 수 있는 곡괭이 단계 = (가진 단계와 주문한 단계 중 높은 것) + 1. 최종 단계까지 샀으면 최대치 + 1
    public static int NextPickaxeLevel(PlayerData data)
    {
        int level = data.pickaxeLevel;
        foreach (ItemStack s in data.pendingOrders) level = Mathf.Max(level, ItemTable.GetPickaxeLevel(s.id));
        return level + 1;
    }

    //다음에 살 수 있는 클로 단계. 규칙은 곡괭이와 같다
    public static int NextClawLevel(PlayerData data)
    {
        int level = data.clawLevel;
        foreach (ItemStack s in data.pendingOrders) level = Mathf.Max(level, ItemTable.GetClawLevel(s.id));
        return level + 1;
    }

    public static ShopState GetState(PlayerData data, ShopEntry entry)
    {
        if (entry == null || !ItemTable.IsKnown(entry.id)) return ShopState.Unknown;

        int pickaxe = ItemTable.GetPickaxeLevel(entry.id);
        if (pickaxe > 0 && pickaxe != NextPickaxeLevel(data)) return ShopState.NotNextLevel;
        int claw = ItemTable.GetClawLevel(entry.id);
        if (claw > 0 && claw != NextClawLevel(data)) return ShopState.NotNextLevel;
        if (ItemTable.IsEndingItem(entry.id) && data.endingSeen) return ShopState.SoldOut;

        if (data.money < entry.price) return ShopState.NotEnoughMoney;
        return ShopState.Buyable;
    }

    //1개 구매: 소지금을 빼고 배송 대기 목록에 넣는다. 살 수 없는 상태면 false
    public static bool TryBuy(PlayerData data, ShopEntry entry)
    {
        ShopState state = GetState(data, entry);
        if (state != ShopState.Buyable)
        {
            Debug.Log($"[상점] 구매 불가 ({state}): {entry?.id}");
            return false;
        }

        data.money -= entry.price;
        if (ItemTable.IsEndingItem(entry.id))
        {
            data.endingSeen = true; //배송 없이 바로 반영 (그날 밤 저장된다)
            Debug.Log($"[상점] {entry.displayName} 구매 -{entry.price}G (소지금 {data.money}G, 엔딩)");
            return true;
        }
        data.AddPendingOrder(entry.id);
        Debug.Log($"[상점] {entry.displayName} 구매 -{entry.price}G (소지금 {data.money}G, 내일 배송)");
        return true;
    }

    //배송 대기 목록을 지급하고 비운다. 다음 날 시작 때 GameManager가 부른다. 지급한 목록을 돌려준다 (풍선 연출용)
    public static List<ItemStack> Deliver(PlayerData data)
    {
        List<ItemStack> delivered = new List<ItemStack>(data.pendingOrders);
        foreach (ItemStack s in delivered)
        {
            int pickaxe = ItemTable.GetPickaxeLevel(s.id);
            int claw = ItemTable.GetClawLevel(s.id);
            if (pickaxe > 0) data.pickaxeLevel = Mathf.Max(data.pickaxeLevel, pickaxe);
            else if (claw > 0) data.clawLevel = Mathf.Max(data.clawLevel, claw);
            else if (ItemTable.IsConsumable(s.id)) data.SetItemCount(s.id, data.GetItemCount(s.id) + s.count);
            else continue;
            Debug.Log($"[배송] {s.id} x{s.count} 도착");
        }
        data.pendingOrders.Clear();
        return delivered;
    }
}
