using System.Collections.Generic;

//아이템 이름(ID)과 최대 보유량 표 (06_Items.md). 이름(ID)은 한 번 정하면 바꾸지 않는다.
//곡괭이/클로 같은 영구 장비는 PlayerData의 단계 값으로 저장하므로 여기에 없다. (배송 주문에서만 ID로 쓴다)
public static class ItemTable
{
    public const string Dynamite1 = "dynamite_1";
    public const string Dynamite2 = "dynamite_2";
    public const string Dynamite3 = "dynamite_3";
    public const string Battery = "battery";
    public const string EnergyDrink = "energy_drink";
    public const string Coffee = "coffee";

    //소모 아이템 전체 목록. 순서가 곧 인벤토리 칸 순서이자 ItemCatalog 표의 순서이므로 바꾸지 말 것.
    public static readonly string[] Consumables = { Dynamite1, Dynamite2, Dynamite3, Battery, EnergyDrink, Coffee };

    //Consumables 안에서의 순서. 없는 ID면 -1
    public static int IndexOf(string id)
    {
        return System.Array.IndexOf(Consumables, id);
    }

    //다이너마이트 ID → 단계(1~3). 다이너마이트가 아니면 0
    public static int GetDynamiteLevel(string id)
    {
        switch (id)
        {
            case Dynamite1: return 1;
            case Dynamite2: return 2;
            case Dynamite3: return 3;
            default: return 0;
        }
    }

    //소모 아이템 ID → 최대 보유량
    static readonly Dictionary<string, int> maxCounts = new Dictionary<string, int>
    {
        { Dynamite1, 3 },
        { Dynamite2, 3 },
        { Dynamite3, 3 },
        { Battery, 1 },
        { EnergyDrink, 3 },
        { Coffee, 3 },
    };

    //등록되지 않은 ID면 false
    public static bool TryGetMax(string id, out int max)
    {
        return maxCounts.TryGetValue(id ?? string.Empty, out max);
    }
}
