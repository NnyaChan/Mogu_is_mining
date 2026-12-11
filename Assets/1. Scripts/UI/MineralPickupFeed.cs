using System.Collections.Generic;
using UnityEngine;

//획득 광물 팝업 관리. (화면 우측 상단에 앵커를 둔 HUD 컨테이너(RectTransform)에 붙인다)
//MiningController.OnBlockMined를 받아 광물 아이콘 팝업을 컨테이너 아래쪽에서 위로 띄운다. 흙은 띄우지 않는다.
//곡괭이·다이너마이트로 캔 광물 모두 띄운다 (정산 집계와 같은 기준). 조난 패널티는 정산에서만 반영된다.
// - 같은 종류가 막 올라가기 시작한 팝업(mergeWindow 안)이 있으면 새로 띄우지 않고 수량만 올린다 (+ 2, + 3…)
// - 여러 종류가 한꺼번에 들어오면(다이너마이트) 순서대로 하나씩 띄운다. 앞 팝업이 spawnSpacing만큼 올라가야 다음 팝업이 나와 서로 겹치지 않는다
// - 동시에 떠 있는 팝업은 최대 maxVisible개. 넘으면 가장 오래된 것부터 지운다
public class MineralPickupFeed : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] MineralPickupPopupUI popupPrefab; //Mineral Acquisition 프리팹

    [Header("연출")]
    [SerializeField] float riseDistance = 120f;  //올라가는 거리(px)
    [SerializeField] float riseSeconds = 1.0f;   //올라가는 시간(초)
    [SerializeField] float fadeInSeconds = 0.15f;  //나타나는 시간(초)
    [SerializeField] float fadeOutSeconds = 0.3f;  //사라지는 시간(초)
    [SerializeField] float playSpeed = 1.5f;       //재생 속도 배율. 올라가기·나타남·사라짐 시간을 이 값으로 나눈다 (1.5 = 1.5배 빠르게)
    [SerializeField] float mergeWindow = 0.3f;     //시작 후 이 시간 안이면 같은 종류를 한 팝업으로 합친다(초)
    [SerializeField] float spawnSpacing = 100f;    //앞 팝업이 이만큼(px) 올라간 뒤 다음 팝업을 띄운다 (팝업 높이 이상이면 겹치지 않음)
    [SerializeField] int maxVisible = 4;           //동시에 떠 있는 최대 개수 (넘으면 가장 오래된 것부터 지움)

    MiningController mining;
    BlockCatalog catalog;

    readonly List<MineralPickupPopupUI> pool = new List<MineralPickupPopupUI>();   //만들어 둔 팝업 전체
    readonly List<MineralPickupPopupUI> active = new List<MineralPickupPopupUI>(); //떠 있는 팝업 (오래된 순)
    readonly List<Pending> pending = new List<Pending>(); //아직 띄우지 않은 대기열 (들어온 순)

    class Pending
    {
        public BlockType type;
        public int count;
    }

    void Awake()
    {
        if (popupPrefab == null) Debug.LogError("[획득 팝업] 팝업 프리팹이 연결되지 않았습니다.");
    }

    void OnEnable()
    {
        mining = FindAnyObjectByType<MiningController>();
        if (mining != null) mining.OnBlockMined += OnBlockMined;
        else Debug.LogWarning("[획득 팝업] MiningController를 찾지 못했습니다.");
    }

    void OnDisable()
    {
        if (mining != null) mining.OnBlockMined -= OnBlockMined;
        mining = null;
    }

    void OnBlockMined(Vector3Int cell, BlockType type)
    {
        if (type == BlockType.Soil || popupPrefab == null) return; //흙은 띄우지 않음

        //1) 막 올라가기 시작한 같은 종류 팝업에 합치기
        foreach (MineralPickupPopupUI p in active)
        {
            if (p.Type == type && p.Elapsed <= mergeWindow)
            {
                p.AddCount();
                return;
            }
        }

        //2) 대기 중인 같은 종류에 합치기
        foreach (Pending q in pending)
        {
            if (q.type == type)
            {
                q.count++;
                return;
            }
        }

        //3) 새로 대기열에 넣기 (앞 팝업이 충분히 올라갔으면 바로 띄운다)
        pending.Add(new Pending { type = type, count = 1 });
        if (CanSpawn()) SpawnNext();
    }

    void Update()
    {
        if (pending.Count > 0 && CanSpawn()) SpawnNext(); //팝업이 일시정지 중엔 안 움직이므로 대기열도 함께 멈춘다
    }

    //가장 최근 팝업이 spawnSpacing만큼 올라갔으면(또는 떠 있는 팝업이 없으면) 다음 팝업을 띄울 수 있다.
    bool CanSpawn()
    {
        if (active.Count == 0) return true;
        return active[active.Count - 1].RisenDistance >= spawnSpacing;
    }

    //대기열 맨 앞을 띄운다.
    void SpawnNext()
    {
        Pending next = pending[0];
        pending.RemoveAt(0);

        //가장 오래된 것부터 지워 자리를 만든다
        while (active.Count >= Mathf.Max(1, maxVisible))
        {
            MineralPickupPopupUI oldest = active[0];
            active.RemoveAt(0);
            oldest.Stop();
        }

        MineralPickupPopupUI popup = GetFromPool();
        active.Add(popup);
        float speed = Mathf.Max(0.01f, playSpeed);
        popup.Play(next.type, next.count, GetIcon(next.type), riseDistance, riseSeconds / speed, fadeInSeconds / speed, fadeOutSeconds / speed);
    }

    MineralPickupPopupUI GetFromPool()
    {
        foreach (MineralPickupPopupUI p in pool)
        {
            if (!p.IsPlaying) return p;
        }
        MineralPickupPopupUI created = Instantiate(popupPrefab, transform);
        created.Finished += OnPopupFinished;
        pool.Add(created);
        return created;
    }

    void OnPopupFinished(MineralPickupPopupUI popup)
    {
        active.Remove(popup);
    }

    Sprite GetIcon(BlockType type)
    {
        if (catalog == null && GameManager.Instance != null) catalog = GameManager.Instance.BlockCatalog;
        if (catalog == null)
        {
            Debug.LogWarning("[획득 팝업] GameManager에 BlockCatalog가 없어 아이콘을 표시할 수 없습니다.");
            return null;
        }
        Sprite icon = catalog.GetIcon(type);
        if (icon == null) Debug.LogWarning($"[획득 팝업] {BlockCatalog.GetDisplayName(type)} 아이콘이 BlockCatalog에 없습니다.");
        return icon;
    }
}
