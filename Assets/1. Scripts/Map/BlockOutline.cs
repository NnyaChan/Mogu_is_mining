using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

//블록 테두리: 남아 있는 블록(흙·광물) 덩어리의 가장자리를 안쪽으로 깎아 낸 듯한 테두리 타일을 LineMap에 깐다.
//테두리는 빈 칸(파낸 공간)이 아니라 빈 칸과 맞닿은 블록 칸 쪽에 그려진다.
//LineMap은 블록 타일맵의 절반 크기 칸이라, 한 칸 = LineMap 2x2칸(사분면)이다.
//블록 칸의 사분면마다 바깥쪽 두 변(가로 이웃·세로 이웃)과 그 사이 대각선 이웃이 비었는지 보고 타일을 고른다.
//  - 두 변 모두 빈 칸               → 바깥 모서리 (블록 덩어리의 튀어나온 꼭짓점)
//  - 한 변만 빈 칸                  → 변
//  - 두 변 막혔고 대각선만 빈 칸     → 안쪽 모서리 점 (파낸 공간의 구석)
//  - 셋 다 막혔음                   → 없음
//맵 생성이 끝나면 전체를 한 번 깔고, 블록이 깨질 때마다 그 칸과 주변 8칸만 다시 계산한다.
public class BlockOutline : MonoBehaviour
{
    [SerializeField] Tilemap lineTilemap;            //테두리를 깔 타일맵 (블록 타일맵과 위치를 맞춘 0.5칸 그리드)
    [SerializeField] bool outlineMapBorder = false;  //맵 범위 바깥(지표면·양옆·바닥)을 빈 칸으로 보고 맵 가장자리 블록에도 테두리를 그릴지

    //TileBreaker·RandomMapGenerator에서 가져오는 참조들
    RandomMapGenerator generator;
    MiningController mining;
    Tilemap frontTilemap;
    Floor floor;

    //사분면 위치: (가로 방향, 세로 방향). -1 = 왼쪽/아래, +1 = 오른쪽/위
    static readonly Vector2Int[] Quadrants =
    {
        new Vector2Int(-1, -1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(1, 1)
    };

    void Awake()
    {
        TileBreaker breaker = FindAnyObjectByType<TileBreaker>();
        generator = FindAnyObjectByType<RandomMapGenerator>();
        mining = FindAnyObjectByType<MiningController>();
        frontTilemap = breaker.FrontTilemap;
        floor = breaker.Floor;
    }

    void OnEnable()
    {
        if (generator != null) generator.OnGenerated += BuildAll;
        if (mining != null) mining.OnBlockBroken += OnBlockBroken;
    }

    void OnDisable()
    {
        if (generator != null) generator.OnGenerated -= BuildAll;
        if (mining != null) mining.OnBlockBroken -= OnBlockBroken;
    }

    void Start()
    {
        //이 스크립트의 Start보다 맵 생성이 먼저 끝났다면 이벤트를 놓쳤으므로 직접 깐다.
        if (generator != null && generator.IsGenerated) BuildAll();
    }

    //맵 전체 테두리를 새로 깐다.
    void BuildAll()
    {
        lineTilemap.ClearAllTiles();

        var positions = new List<Vector3Int>();
        var tiles = new List<TileBase>();
        for (int y = generator.BottomCellY; y <= generator.TopCellY; y++)
        {
            for (int x = generator.LeftCellX; x <= generator.RightCellX; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (!IsSolid(cell)) continue; //테두리는 블록 칸에만 깐다
                foreach (Vector2Int q in Quadrants)
                {
                    TileBase tile = PickTile(cell, q);
                    if (tile == null) continue;
                    positions.Add(LineCell(cell, q));
                    tiles.Add(tile);
                }
            }
        }
        lineTilemap.SetTiles(positions.ToArray(), tiles.ToArray());
        Debug.Log($"[테두리] 전체 생성: {positions.Count}칸");
    }

    //블록이 깨지면 그 칸(새로 빈 칸이 됨 → 테두리 지움)과 주변 8칸을 다시 계산한다.
    void OnBlockBroken(Vector3Int broken)
    {
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                RefreshCell(broken + new Vector3Int(dx, dy, 0));
            }
        }
    }

    void RefreshCell(Vector3Int cell)
    {
        bool solid = IsSolid(cell) && InMapRange(cell);
        foreach (Vector2Int q in Quadrants)
        {
            lineTilemap.SetTile(LineCell(cell, q), solid ? PickTile(cell, q) : null);
        }
    }

    //블록 칸의 사분면 하나에 깔 타일을 고른다. 없으면 null.
    TileBase PickTile(Vector3Int cell, Vector2Int q)
    {
        OutlineTileSet set = GetTileSet(cell);
        if (set == null) return null;

        bool side = IsOpen(cell + new Vector3Int(q.x, 0, 0));    //가로 이웃 (왼쪽 사분면이면 왼쪽 칸)
        bool vertical = IsOpen(cell + new Vector3Int(0, q.y, 0)); //세로 이웃 (위쪽 사분면이면 위 칸)
        bool left = q.x < 0;
        bool top = q.y > 0;

        if (side && vertical) //두 변 모두 빈 칸 → 바깥 모서리
            return top ? (left ? set.cornerTopLeft : set.cornerTopRight)
                       : (left ? set.cornerBottomLeft : set.cornerBottomRight);
        if (side) //가로 쪽만 빈 칸 → 세로선
            return left ? set.edgeLeft : set.edgeRight;
        if (vertical) //세로 쪽만 빈 칸 → 가로선
            return top ? set.edgeTop : set.edgeBottom;

        bool diagonal = IsOpen(cell + new Vector3Int(q.x, q.y, 0));
        if (diagonal) //대각선만 빈 칸 → 안쪽 모서리 점
            return top ? (left ? set.innerTopLeft : set.innerTopRight)
                       : (left ? set.innerBottomLeft : set.innerBottomRight);
        return null;
    }

    //블록이 남아 있는 칸인가
    bool IsSolid(Vector3Int cell) => frontTilemap.HasTile(cell);

    //테두리 기준으로 "빈 칸"인가. 맵 바깥은 outlineMapBorder일 때만 빈 칸으로 본다 (끄면 맵 가장자리에 테두리가 안 생김).
    bool IsOpen(Vector3Int cell)
    {
        if (IsSolid(cell)) return false;
        return outlineMapBorder || InMapRange(cell);
    }

    //맵 범위 안의 칸인가
    bool InMapRange(Vector3Int cell)
    {
        return cell.x >= generator.LeftCellX && cell.x <= generator.RightCellX
            && cell.y >= generator.BottomCellY && cell.y <= generator.TopCellY;
    }

    //그 칸이 속한 층의 테두리 타일 묶음
    OutlineTileSet GetTileSet(Vector3Int cell)
    {
        int index = floor.GetFloorIndex(generator.TopCellY - cell.y);
        return floor.floorData[index].outline;
    }

    //블록 칸의 사분면 → LineMap 칸 좌표. 월드 좌표로 바꿔서 찾으므로 두 그리드의 칸 크기 비율과 상관없이 맞는다.
    Vector3Int LineCell(Vector3Int cell, Vector2Int q)
    {
        Vector3 min = frontTilemap.CellToWorld(cell);                            //블록 칸 왼쪽 아래
        Vector3 size = frontTilemap.CellToWorld(cell + new Vector3Int(1, 1, 0)) - min; //블록 칸 크기
        Vector3 center = min + new Vector3(size.x * (q.x < 0 ? 0.25f : 0.75f), size.y * (q.y < 0 ? 0.25f : 0.75f), 0f);
        return lineTilemap.WorldToCell(center);
    }
}
