using System;
using System.Collections.Generic;
using UnityEngine;

//이름(ID)과 개수 한 줄. JsonUtility는 Dictionary를 저장하지 못해서 목록으로 둔다.
[Serializable]
public class ItemStack
{
    public string id;
    public int count;
}

//시세 이벤트 발생 기록 한 줄 (몇 일차에 어떤 이벤트가 발생했는지)
[Serializable]
public class MarketEventRecord
{
    public int day;
    public string id; //MarketEventCatalog의 이벤트 ID
}

//세이브 대상 플레이어 데이터. 필드를 추가하는 것은 안전하지만(기존 세이브는 기본값으로 채워짐),
//이름/타입을 바꾸면 기존 세이브를 읽지 못하므로 version을 올리고 변환을 고려할 것. (→ Docs/09_Save_Data_Test.md)
[Serializable]
public class PlayerData
{
    public const int CurrentVersion = 1;
    public const int MaxClawLevel = 3;

    public int version = CurrentVersion;
    public int day = 1;           //다음에 시작할 일차 (일차 종료 시 +1한 뒤 저장하므로 저장된 값은 다음 날)
    public int money = 0;         //소지금(G). 마이너스 가능, 한도 없음
    public int pickaxeLevel = 1;  //1~6, 기본 곡괭이(Lv1)는 증정
    public int clawLevel = 0;     //0 = 없음, 1~3 = 클로 +1~+3
    public bool endingSeen = false; //엔딩 아이템(운석 파괴)을 사서 엔딩을 봤는지. 본 뒤로는 상점에 안 나오고 배경이 바뀐다 (EndingBackground)

    //세이브 슬롯 정보 (불러오기 화면 표시용)
    public string saveName = "";  //사용자가 정한 파일 이름. 비어 있으면 "파일{슬롯 번호}"로 표시
    public long savedAtTicks = 0; //마지막 저장 시각 (현실 시간, DateTime.Ticks). 저장할 때 SaveSystem이 기록한다

    public List<ItemStack> items = new List<ItemStack>();         //소모 아이템 보유량 (0개는 저장 안 함)
    public List<ItemStack> pendingOrders = new List<ItemStack>(); //배송 대기 주문 (다음 날 아침 도착)

    //획득한 광물 (id = BlockType 이름, 예: "Gold"). 흙은 집계하지 않는다.
    //일차 종료 시 정산(Settlement.Apply)되면 비워진다.
    public List<ItemStack> todayMinerals = new List<ItemStack>();

    //시세 이벤트 (MarketEvents.Roll). 시드는 슬롯마다 한 번 정해져 같은 날은 항상 같은 결과가 나오게 한다.
    //(기존 세이브에 값이 없으면 새로 정해진 값이 그날 밤 저장된다)
    public int marketSeed = Guid.NewGuid().GetHashCode();
    public List<MarketEventRecord> marketEventHistory = new List<MarketEventRecord>(); //발생한 이벤트 기록 (중복 금지, 최근 10일 제한 판정용)

    public void AddMineral(BlockType type, int amount = 1)
    {
        if (type == BlockType.Soil || amount <= 0) return;

        string id = type.ToString();
        ItemStack stack = todayMinerals.Find(s => s.id == id);
        if (stack == null) todayMinerals.Add(new ItemStack { id = id, count = amount });
        else stack.count += amount;
    }

    public int GetMineralCount(BlockType type)
    {
        ItemStack stack = todayMinerals.Find(s => s.id == type.ToString());
        return stack != null ? stack.count : 0;
    }

    public void ClearMinerals()
    {
        todayMinerals.Clear();
    }

    public int GetItemCount(string id)
    {
        ItemStack stack = items.Find(s => s.id == id);
        return stack != null ? stack.count : 0;
    }

    //개수를 설정한다 (0 미만은 0, 최대 보유량 없음). 소모 아이템이 아닌 ID는 거부한다. 실제로 설정된 개수를 반환.
    public int SetItemCount(string id, int count)
    {
        if (!ItemTable.IsConsumable(id))
        {
            Debug.LogWarning($"[세이브] 등록되지 않은 아이템 ID: {id}");
            return GetItemCount(id);
        }

        count = Mathf.Max(0, count);
        items.RemoveAll(s => s.id == id);
        if (count > 0) items.Add(new ItemStack { id = id, count = count });
        return count;
    }

    //배송 대기 중인 개수 (상점 주문, 다음 날 아침 도착)
    public int GetPendingCount(string id)
    {
        ItemStack stack = pendingOrders.Find(s => s.id == id);
        return stack != null ? stack.count : 0;
    }

    //배송 대기 목록에 하나 더한다
    public void AddPendingOrder(string id, int amount = 1)
    {
        if (amount <= 0) return;
        ItemStack stack = pendingOrders.Find(s => s.id == id);
        if (stack == null) pendingOrders.Add(new ItemStack { id = id, count = amount });
        else stack.count += amount;
    }

    //불러온 값이 범위를 벗어났거나 비어 있으면 보정한다.
    public void Sanitize()
    {
        day = Mathf.Max(1, day);
        pickaxeLevel = Mathf.Clamp(pickaxeLevel, 1, BlockCatalog.ToolLevelCount);
        clawLevel = Mathf.Clamp(clawLevel, 0, MaxClawLevel);

        if (saveName == null) saveName = "";
        if (savedAtTicks < 0 || savedAtTicks > DateTime.MaxValue.Ticks) savedAtTicks = 0; //깨진 값이면 "기록 없음"으로

        if (items == null) items = new List<ItemStack>();
        items.RemoveAll(s => s == null || !ItemTable.IsConsumable(s.id) || s.count <= 0);

        if (todayMinerals == null) todayMinerals = new List<ItemStack>();
        todayMinerals.RemoveAll(s => s == null || s.count <= 0
            || !Enum.TryParse(s.id, out BlockType t) || t == BlockType.Soil); //알 수 없는 이름/흙은 버림

        if (pendingOrders == null) pendingOrders = new List<ItemStack>();
        pendingOrders.RemoveAll(s => s == null || !ItemTable.IsKnown(s.id) || ItemTable.IsEndingItem(s.id) || s.count <= 0); //알 수 없는 주문은 버림 (엔딩 아이템은 주문으로 들어가지 않음)

        if (marketEventHistory == null) marketEventHistory = new List<MarketEventRecord>();
        marketEventHistory.RemoveAll(r => r == null || string.IsNullOrEmpty(r.id));
    }
}
