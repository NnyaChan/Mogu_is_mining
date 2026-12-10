using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

//랜덤 맵 생성: Floor 에셋의 층별 데이터를 읽어 Tilemap에 SetTile로 광물/흙 타일을 깐다.
//이 오브젝트의 위치가 맵 좌상단 기준점이며, 층은 위에서 아래로 차례대로 쌓인다.
public class RandomMapGenerator : MonoBehaviour
{
    [SerializeField] Tilemap tilemap; //블록(광물/흙)을 깔 타일맵
    [SerializeField] Floor floors;    //층 데이터 에셋

    readonly List<Vector3Int> floorCells = new List<Vector3Int>(); //지금 생성 중인 층의 모든 칸 (섞은 뒤 뒤에서부터 꺼내 쓴다)
    System.Random rng;
    Vector3Int originCell; //맵 좌상단 칸. 생성이 끝나도 변하지 않는다 (지상/지하, 층 판정의 기준)

    //맵 범위 (셀 좌표). Awake에서 계산하므로 다른 스크립트의 Start부터 읽을 수 있다.
    public int TopCellY => originCell.y;   //맵 최상단 줄
    public int LeftCellX => originCell.x;  //맵 왼쪽 끝 열
    public int RightCellX { get; private set; }  //맵 오른쪽 끝 열 (가장 넓은 층 기준)
    public int BottomCellY { get; private set; } //맵 맨 아래 줄

    public bool IsGenerated { get; private set; } //맵 생성이 끝났는가
    public event System.Action OnGenerated;       //맵 생성 완료 (블록 테두리 등 생성 결과를 읽는 쪽용)

    void Awake()
    {
        //다른 스크립트의 Start보다 먼저 기준 좌표가 준비되도록 Awake에서 계산한다.
        //오브젝트 위치를 칸 좌표로 바꿀 때 다른 스크립트와 같은 기준(WorldToCell)을 쓴다.
        originCell = tilemap.WorldToCell(transform.position);

        int maxWidth = 0;
        int totalRows = 0;
        foreach (FloorData data in floors.floorData)
        {
            maxWidth = Mathf.Max(maxWidth, data.floorWidth);
            totalRows += data.floorLength;
        }
        RightCellX = LeftCellX + maxWidth - 1;
        BottomCellY = TopCellY - totalRows + 1;
    }

    void Start()
    {
        rng = new System.Random((int)System.DateTime.Now.Ticks);

        int floorTopY = TopCellY;
        foreach (FloorData data in floors.floorData)
        {
            CollectShuffledCells(data, floorTopY);
            PlaceTiles(data);
            floorTopY -= data.floorLength; //다음 층은 세로 길이만큼 아래에서 시작
        }

        IsGenerated = true;
        OnGenerated?.Invoke();
    }

    //층 범위의 모든 칸을 모은 뒤 섞는다 (피셔-예이츠 셔플).
    void CollectShuffledCells(FloorData floor, int floorTopY)
    {
        floorCells.Clear();
        for (int x = LeftCellX; x < LeftCellX + floor.floorWidth; x++)
        {
            for (int y = floorTopY; y > floorTopY - floor.floorLength; y--)
            {
                floorCells.Add(new Vector3Int(x, y, 0));
            }
        }

        int n = floorCells.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            (floorCells[k], floorCells[n]) = (floorCells[n], floorCells[k]);
        }
    }

    //섞인 칸에 광물을 개수만큼 깔고, 남은 칸은 전부 흙으로 채운다.
    void PlaceTiles(FloorData floor)
    {
        int n = floorCells.Count - 1; //아직 쓰지 않은 마지막 칸의 인덱스

        //광물 종류만큼 반복 (뒤쪽 = 희귀한 광물부터 배치)
        for (int i = floor.minerals.Length - 1; i >= 0; i--)
        {
            MineralData mineral = floor.minerals[i];
            //System.Random.Next는 max가 제외되므로 +1 (기획서의 '최대 N개'를 포함하기 위함)
            int count = rng.Next(mineral.min, Mathf.Max(mineral.min, mineral.max) + 1);

            for (int k = 0; k < count && n >= 0; k++) //칸이 소진되면 즉시 종료
            {
                tilemap.SetTile(floorCells[n], mineral.mineralTileBase);
                n--;
            }
        }

        //남은 칸은 흙. 바리에이션이 있으면 종류별로 같은 개수씩 나눠 깐다.
        //칸이 이미 섞여 있으므로 차례대로 돌아가며 배정해도 위치는 무작위로 섞인다.
        TileBase[] soils = GetSoilTiles(floor);
        for (int k = 0; n >= 0; n--, k++)
        {
            tilemap.SetTile(floorCells[n], soils[k % soils.Length]);
        }
    }

    //흙 바리에이션 목록 (빈 칸은 제외). 하나도 없으면 기본 흙 타일 하나만 쓴다.
    static TileBase[] GetSoilTiles(FloorData floor)
    {
        List<TileBase> list = new List<TileBase>();
        if (floor.soilTiles != null)
        {
            foreach (TileBase tile in floor.soilTiles)
            {
                if (tile != null) list.Add(tile);
            }
        }
        if (list.Count == 0) list.Add(floor.soilTile);
        return list.ToArray();
    }
}

/*
 *  [맵 배치 구현 방식 설계]
 *   0. 해당 층의 범위 내의 모든 칸 좌표(x, y)를 층별 리스트에 넣고 섞는다.
 *   1. 광물의 최소/최대치 사이에서 랜덤값 뽑기 (이번 일차에 나올 해당 광물의 수)
 *   2. 뽑은 랜덤값만큼 광물 배치. (리스트 뒤에서부터 꺼내는 스택 방식)
 *   3. 해당 층의 광물 배치가 끝났다면, 남은 좌표는 흙으로 배치. (흙 바리에이션이 있으면 종류별로 같은 개수씩 돌아가며 배정)
 *   4. 이를 모든 층이 배치될 때 까지 반복.
 *
 *  [참고사항]
 *   - 제너레이터 스크립트가 붙은 오브젝트 자체를 기준좌표로 삼고 X좌표는 +, Y좌표는 -로 해서 우측 하단으로 생성되도록 함.
 *   - 유니티 SetTile 기능을 사용해서 최적화. 절대!!!! 개별 프리팹으로 만들지 말 것!
 *   - 테스트를 고려하면 시드값을 넣어 오류상황 재현이 필요할 수도 있긴 한데, 이건 후순위로 뺄 것.
 */
