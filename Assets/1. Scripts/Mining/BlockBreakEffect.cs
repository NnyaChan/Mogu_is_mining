using UnityEngine;
using UnityEngine.Tilemaps;

//채굴 진행도에 맞춰 블록 위에 파괴 애니메이션(균열 등)을 보여주고, 블록이 부서지면 그 칸에 파괴 이펙트(파티클)를 재생한다.
//마법봉으로 캔 블록은 마법봉 전용 파괴 이펙트를 쓴다. (다이너마이트로 부서진 블록은 일반 파괴 이펙트)
//일반 파괴 이펙트의 파티클 그림은 부서진 칸이 속한 층의 기본 흙 타일 스프라이트로 바꿔서 재생한다.
//MiningController의 이벤트와 Progress만 읽고, 채굴 로직은 건드리지 않는다.
public class BlockBreakEffect : MonoBehaviour
{
    [SerializeField] GameObject effectPrefab; //Break_Animation 프리팹
    [Tooltip("비워두면 Animator의 기본 상태를 자동으로 사용. 동작하지 않으면 Animator 창의 상태 이름을 적을 것")]
    [SerializeField] string stateName = "";
    [Tooltip("블록이 부서지는 순간 그 칸에서 한 번 재생할 파티클 프리팹 (Effect). 비워두면 재생하지 않는다")]
    [SerializeField] GameObject breakParticlePrefab;
    [Tooltip("마법봉(곡괭이 Lv6)으로 캔 블록이 부서질 때 재생할 파티클 프리팹 (Magic_Effect). 비워두면 위의 일반 파괴 이펙트를 쓴다")]
    [SerializeField] GameObject magicBreakParticlePrefab;
    [Tooltip("마법봉으로 캘 때도 균열 애니메이션을 보여줄지")]
    [SerializeField] bool showCrackWithMagicWand = true;

    MiningController mining;
    Tilemap frontTilemap;
    TileBreaker tileBreaker;
    RandomMapGenerator mapGenerator;
    Sprite[] floorSoilSprites; //층별 기본 흙 스프라이트 (못 찾은 층은 null = 프리팹 원래 그림)
    GameObject effect;
    Animator animator;
    int stateHash;

    void Start()
    {
        mining = FindAnyObjectByType<MiningController>();
        tileBreaker = FindAnyObjectByType<TileBreaker>();
        frontTilemap = tileBreaker.FrontTilemap;
        mapGenerator = FindAnyObjectByType<RandomMapGenerator>();
        CacheFloorSoilSprites();

        effect = Instantiate(effectPrefab);
        effect.SetActive(false);
        animator = effect.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            Debug.LogError("[채굴 연출] 프리팹에서 Animator를 찾지 못했습니다.");
            enabled = false;
            return;
        }
        animator.speed = 0f; //재생 위치를 코드가 직접 정하므로 자동 재생은 끈다
        if (!string.IsNullOrEmpty(stateName)) stateHash = Animator.StringToHash(stateName);

        mining.OnMiningStarted += OnStarted;
        mining.OnMiningCancelled += Hide;
        mining.OnBlockBroken += OnBroken;
    }

    void OnDestroy()
    {
        if (mining == null) return;
        mining.OnMiningStarted -= OnStarted;
        mining.OnMiningCancelled -= Hide;
        mining.OnBlockBroken -= OnBroken;
    }

    void Update()
    {
        if (effect.activeSelf && mining.IsMining)
        {
            Apply(mining.Progress);
        }
    }

    void OnStarted(Vector3Int cell, float duration)
    {
        if (!showCrackWithMagicWand && mining.IsMagicWand) { Hide(); return; }

        effect.transform.position = frontTilemap.GetCellCenterWorld(cell);
        effect.SetActive(true);

        if (stateHash == 0)
        {
            //기본 상태의 해시를 한 번 읽어온다. 활성화 직후 한 번 갱신해야 값이 들어온다.
            animator.Update(0f);
            stateHash = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        }
        Apply(0f);
    }

    void OnBroken(Vector3Int cell)
    {
        Hide();
        //마법봉으로 캔 블록이면 마법봉 전용 이펙트 (비어 있으면 일반 이펙트). BreakingWithTool은 이 이벤트 안에서만 의미가 있다
        bool magic = mining.BreakingWithTool && mining.IsMagicWand && magicBreakParticlePrefab != null;
        if (magic)
        {
            PlayBreakParticle(cell, magicBreakParticlePrefab, null); //마법봉 이펙트는 그림을 바꾸지 않는다
        }
        else
        {
            PlayBreakParticle(cell, breakParticlePrefab, GetSoilSprite(cell));
        }
    }

    //부서진 칸 중앙에 파티클을 하나 만들어 한 번 재생하고, 다 끝나면 지운다 (OneShotParticle).
    //다이너마이트로 여러 칸이 동시에 부서지거나, 마법봉 애니메이션 한 번 동안 여러 칸을 캐도 칸마다 하나씩 나온다.
    //sprite가 있으면 만든 이펙트의 Texture Sheet Animation(Sprite 모드) 그림을 바꾼다. (원본 프리팹은 그대로)
    void PlayBreakParticle(Vector3Int cell, GameObject prefab, Sprite sprite)
    {
        GameObject obj = OneShotParticle.Spawn(prefab, frontTilemap.GetCellCenterWorld(cell));
        if (obj == null || sprite == null) return;

        foreach (ParticleSystem ps in obj.GetComponentsInChildren<ParticleSystem>())
        {
            ParticleSystem.TextureSheetAnimationModule sheet = ps.textureSheetAnimation;
            if (!sheet.enabled || sheet.mode != ParticleSystemAnimationMode.Sprites || sheet.spriteCount == 0) continue;
            for (int i = 0; i < sheet.spriteCount; i++) sheet.SetSprite(i, sprite);
        }
    }

    //층마다 기본 흙 타일(흙 바리에이션의 첫 번째, 비어 있으면 soilTile)의 스프라이트를 미리 꺼내 둔다.
    void CacheFloorSoilSprites()
    {
        Floor floor = tileBreaker.Floor;
        if (floor == null || floor.floorData == null) return;

        floorSoilSprites = new Sprite[floor.floorData.Length];
        for (int i = 0; i < floor.floorData.Length; i++)
        {
            FloorData data = floor.floorData[i];
            TileBase soil = (data.soilTiles != null && data.soilTiles.Length > 0 && data.soilTiles[0] != null)
                ? data.soilTiles[0]
                : data.soilTile;

            if (soil is Tile tile && tile.sprite != null)
            {
                floorSoilSprites[i] = tile.sprite;
            }
            else if (soil != null)
            {
                Debug.LogWarning($"[채굴 연출] {i + 1}층 흙 타일에서 스프라이트를 찾지 못해 파괴 이펙트 기본 그림을 씁니다: {soil.name}");
            }
        }
    }

    //칸이 속한 층의 기본 흙 스프라이트. 못 찾으면 null (프리팹 원래 그림)
    Sprite GetSoilSprite(Vector3Int cell)
    {
        if (floorSoilSprites == null || mapGenerator == null) return null;
        int depth = mapGenerator.TopCellY - cell.y; //맵 최상단 줄 = 0
        int index = tileBreaker.Floor.GetFloorIndex(depth);
        return index >= 0 && index < floorSoilSprites.Length ? floorSoilSprites[index] : null;
    }

    void Hide() { effect.SetActive(false); }

    //progress(0~1)에 해당하는 프레임으로 즉시 이동. 1이면 반복 클립에서 처음으로 돌아갈 수 있어 살짝 줄인다.
    void Apply(float progress)
    {
        animator.Play(stateHash, 0, Mathf.Clamp(progress, 0f, 0.999f));
        animator.Update(0f);
    }
}