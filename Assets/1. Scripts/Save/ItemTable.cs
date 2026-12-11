//아이템 이름(ID) 표 (06_Items.md). 이름(ID)은 한 번 정하면 바꾸지 않는다.
//곡괭이/클로 같은 영구 장비는 PlayerData의 단계 값으로 저장한다. 주문 ID(pickaxe_N, claw_N)는 상점·배송 대기 목록에서만 쓴다.
public static class ItemTable
{
    public const string Dynamite1 = "dynamite_1";
    public const string Dynamite2 = "dynamite_2";
    public const string Dynamite3 = "dynamite_3";
    public const string Battery = "battery";
    public const string EnergyDrink = "energy_drink";
    public const string Coffee = "coffee";

    //엔딩 아이템 (운석 파괴). 상점에서 사는 즉시 엔딩 컷신이 나오고, 한 번 사면 다시 살 수 없다.
    //배송 대기 목록에 들어가지 않고 PlayerData.endingSeen으로 저장한다.
    public const string Meteor = "meteor";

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

    //소모 아이템 ID인가. (최대 보유량은 없다. 2026-12-04 기획 변경)
    public static bool IsConsumable(string id)
    {
        return IndexOf(id) >= 0;
    }

    //영구 장비 주문 ID (상점·배송 전용). 곡괭이 pickaxe_2 ~ pickaxe_6, 클로 claw_1 ~ claw_3
    public const string PickaxePrefix = "pickaxe_";
    public const string ClawPrefix = "claw_";

    public static string PickaxeId(int level) { return PickaxePrefix + level; }
    public static string ClawId(int level) { return ClawPrefix + level; }

    //곡괭이 주문 ID → 단계(2~6). 곡괭이가 아니거나 범위 밖이면 0
    public static int GetPickaxeLevel(string id)
    {
        return ParseLevel(id, PickaxePrefix, 2, BlockCatalog.ToolLevelCount);
    }

    //클로 주문 ID → 단계(1~3). 클로가 아니거나 범위 밖이면 0
    public static int GetClawLevel(string id)
    {
        return ParseLevel(id, ClawPrefix, 1, PlayerData.MaxClawLevel);
    }

    //엔딩 아이템 ID인가
    public static bool IsEndingItem(string id)
    {
        return id == Meteor;
    }

    //상점에서 팔 수 있는 ID인가 (엔딩 아이템 외에는 배송 대기 목록에 들어갈 수 있는 ID)
    public static bool IsKnown(string id)
    {
        return IsConsumable(id) || GetPickaxeLevel(id) > 0 || GetClawLevel(id) > 0 || IsEndingItem(id);
    }

    static int ParseLevel(string id, string prefix, int min, int max)
    {
        if (id == null || !id.StartsWith(prefix)) return 0;
        if (!int.TryParse(id.Substring(prefix.Length), out int level)) return 0;
        return (level >= min && level <= max) ? level : 0;
    }
}
