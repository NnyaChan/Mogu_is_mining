using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

//블록 종류. 순서가 곧 표의 열 순서이므로 바꾸지 말 것. (Soil=0, 이후 광물 10종)
public enum BlockType
{
    Soil,
    Stone, Copper, Lead, Iron, Gold, Obsidian, Sapphire, Emerald, Ruby, Diamond
}

//타일 → 블록 종류 매핑 + 곡괭이 단계별 채굴시간 표 + 광물 기본 가격표
[CreateAssetMenu(fileName = "BlockCatalog", menuName = "MyGame/Block Catalog")]
public class BlockCatalog : ScriptableObject
{
    [Serializable]
    public class TileEntry
    {
        public TileBase tile;
        public BlockType type;
    }

    public const int ToolLevelCount = 6; //곡괭이 1~6Lv
    public const int FloorCount = 5;
    const int MineralCount = 10;         //돌 ~ 다이아몬드

    [Header("타일 → 블록 종류")]
    public TileEntry[] tiles;

    [Header("광물 채굴시간(초) [도구Lv × 광물]  -1 = 채굴불가, 0 = 즉시")]
    [Tooltip("열 순서: 돌, 구리, 납, 철, 금, 흑요석, 사파이어, 에메랄드, 루비, 다이아몬드 / 행: 1Lv~6Lv")]
    public float[] mineralTimes = new float[ToolLevelCount * MineralCount];

    [Header("흙 채굴시간(초) [도구Lv × 층]  -1 = 채굴불가, 0 = 즉시")]
    [Tooltip("열 순서: 1층~5층 / 행: 1Lv~6Lv")]
    public float[] soilTimes = new float[ToolLevelCount * FloorCount];

    [Header("광물 기본 가격(G) [광물]  흙은 판매가 없다(0G)")]
    [Tooltip("순서: 돌, 구리, 납, 철, 금, 흑요석, 사파이어, 에메랄드, 루비, 다이아몬드")]
    public int[] mineralPrices = new int[MineralCount];

    [Header("광물 아이콘 [광물]  정산 화면 등에 표시")]
    [Tooltip("순서: 돌, 구리, 납, 철, 금, 흑요석, 사파이어, 에메랄드, 루비, 다이아몬드")]
    public Sprite[] mineralIcons = new Sprite[MineralCount];

    Dictionary<TileBase, BlockType> lookup;

    void OnEnable() { lookup = null; }

    public bool TryGetBlockType(TileBase tile, out BlockType type)
    {
        type = BlockType.Soil;
        if (tile == null) return false;

        if (lookup == null)
        {
            lookup = new Dictionary<TileBase, BlockType>();
            foreach (TileEntry entry in tiles)
            {
                if (entry.tile != null) lookup[entry.tile] = entry.type;
            }
        }
        return lookup.TryGetValue(tile, out type);
    }

    //채굴시간(초)을 반환. -1이면 채굴 불가, 0이면 즉시 채굴.
    //toolLevel은 1~6, floorIndex는 0~4 (흙 블록에만 사용됨. 광물 시간은 층과 무관)
    public float GetMiningTime(int toolLevel, BlockType type, int floorIndex)
    {
        int t = toolLevel - 1;
        if (t < 0 || t >= ToolLevelCount) return -1f;

        if (type == BlockType.Soil)
        {
            if (floorIndex < 0 || floorIndex >= FloorCount) return -1f;
            return ReadTable(soilTimes, t * FloorCount + floorIndex);
        }

        int m = (int)type - 1; //Stone = 0

        //그 층의 흙을 캘 수 없는 도구라면, 그 층의 광물도 캘 수 없다.
        if (floorIndex >= 0 && floorIndex < FloorCount
            && ReadTable(soilTimes, t * FloorCount + floorIndex) < 0f)
        {
            return -1f;
        }

        return ReadTable(mineralTimes, t * MineralCount + m);
    }

    //광물 기본 가격(G)을 반환. 흙이나 표에 없는 값은 0.
    //뉴스 시세 변동(로드맵 6번)이 생기면 그날의 배율은 호출하는 쪽(정산)에서 곱한다.
    public int GetBasePrice(BlockType type)
    {
        if (type == BlockType.Soil) return 0;
        int m = (int)type - 1; //Stone = 0
        if (mineralPrices == null || m < 0 || m >= mineralPrices.Length)
        {
            Debug.LogError($"[블록표] 가격표 크기가 맞지 않습니다. 인스펙터에서 광물 {MineralCount}칸을 채우세요. ({type})");
            return 0;
        }
        return mineralPrices[m];
    }

    //광물 아이콘을 반환. 흙이나 비어 있는 칸은 null.
    public Sprite GetIcon(BlockType type)
    {
        if (type == BlockType.Soil) return null;
        int m = (int)type - 1; //Stone = 0
        if (mineralIcons == null || m < 0 || m >= mineralIcons.Length)
        {
            Debug.LogWarning($"[블록표] 아이콘 표 크기가 맞지 않습니다. 인스펙터에서 광물 {MineralCount}칸을 채우세요. ({type})");
            return null;
        }
        return mineralIcons[m];
    }

    //화면 표시용 한글 이름 (정산 화면 등). BlockType 순서와 같다.
    static readonly string[] DisplayNames =
    {
        "흙", "돌", "구리", "납", "철", "금", "흑요석", "사파이어", "에메랄드", "루비", "다이아몬드"
    };

    public static string GetDisplayName(BlockType type)
    {
        int i = (int)type;
        return (i >= 0 && i < DisplayNames.Length) ? DisplayNames[i] : type.ToString();
    }

    float ReadTable(float[] table, int index)
    {
        if (table == null || index < 0 || index >= table.Length)
        {
            Debug.LogError($"[블록표] 표 크기가 맞지 않습니다. 인스펙터에서 표 크기를 확인하세요. (index {index})");
            return -1f;
        }
        return table[index];
    }
}
