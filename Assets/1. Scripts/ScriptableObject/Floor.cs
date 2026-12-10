using System;
using UnityEngine;
using UnityEngine.Tilemaps;

//전체 층의 데이터
[CreateAssetMenu(fileName = "New Floors Data", menuName = "MyGame/Floors")]
public class Floor : ScriptableObject
{
    [Header("층 데이터")]
    public FloorData[] floorData;

    //맵 최상단 줄로부터의 깊이(0 = 최상단 줄)를 받아 층 인덱스(0~4)를 반환한다.
    //층별 세로길이를 누적해서 판정하므로 층마다 길이가 달라져도 동작한다.
    public int GetFloorIndex(int depth)
    {
        if (depth < 0) return 0;
        int accumulated = 0;
        for (int i = 0; i < floorData.Length; i++)
        {
            accumulated += floorData[i].floorLength;
            if (depth < accumulated) return i;
        }
        return floorData.Length - 1; //맵 바깥(더 아래)이면 마지막 층으로 취급
    }
}

//각 층의 광물 데이터
[Serializable]
public class FloorData
{
    [Tooltip("해당 층의 가로 칸 수")]
    public int floorWidth;
    [Tooltip("해당 층의 세로 칸 수")]
    public int floorLength;
    [Tooltip("해당 층의 흙 타일 (아래 흙 바리에이션이 비어 있을 때만 사용)")]
    public TileBase soilTile;
    [Tooltip("해당 층의 흙 바리에이션. 광물을 깔고 남은 칸을 이 타일들로 같은 비율로 나눠 섞어 깐다")]
    public TileBase[] soilTiles;
    [Tooltip("해당 층의 뒷배경 타일")]
    public TileBase backTile;
    [Tooltip("해당 층의 등장 광물")]
    public MineralData[] minerals;
    [Tooltip("해당 층 블록 테두리 타일 (LineMap에 깐다)")]
    public OutlineTileSet outline;
}

//블록 테두리 타일 묶음. 빈 칸 한 칸을 LineMap 4칸(사분면)으로 나눠, 사분면마다 아래 중 하나를 깐다.
//괄호 안 번호는 Outline_N.png 시트를 자른 스프라이트 번호(Outline_N_번호)다.
[Serializable]
public class OutlineTileSet
{
    [Header("모서리 (빈 칸의 두 변이 모두 블록일 때)")]
    [Tooltip("Outline_N_0")] public TileBase cornerTopLeft;
    [Tooltip("Outline_N_1")] public TileBase cornerTopRight;
    [Tooltip("Outline_N_4")] public TileBase cornerBottomLeft;
    [Tooltip("Outline_N_5")] public TileBase cornerBottomRight;

    [Header("변 (한쪽만 블록일 때)")]
    [Tooltip("Outline_N_10")] public TileBase edgeTop;
    [Tooltip("Outline_N_9")] public TileBase edgeBottom;
    [Tooltip("Outline_N_11")] public TileBase edgeLeft;
    [Tooltip("Outline_N_8")] public TileBase edgeRight;

    [Header("모서리 점 (두 변은 비었고 대각선만 블록일 때)")]
    [Tooltip("Outline_N_7")] public TileBase innerTopLeft;
    [Tooltip("Outline_N_6")] public TileBase innerTopRight;
    [Tooltip("Outline_N_3")] public TileBase innerBottomLeft;
    [Tooltip("Outline_N_2")] public TileBase innerBottomRight;
}

//각 광물 개별의 데이터
[Serializable]
public class MineralData
{
    [Tooltip("해당 광물의 타일베이스")]
    public TileBase mineralTileBase;
    [Tooltip("층 내 해당 광물의 최소값")]
    public int min;
    [Tooltip("층 내 해당 광물의 최대값 (이 값도 나올 수 있음)")]
    public int max;
}