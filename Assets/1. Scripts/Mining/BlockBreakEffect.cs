using UnityEngine;
using UnityEngine.Tilemaps;

//채굴 진행도에 맞춰 블록 위에 파괴 애니메이션(균열 등)을 보여주고, 블록이 부서지면 그 칸에 파괴 이펙트(파티클)를 재생한다.
//마법봉으로 캔 블록은 마법봉 전용 파괴 이펙트를 쓴다. (다이너마이트로 부서진 블록은 일반 파괴 이펙트)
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
    GameObject effect;
    Animator animator;
    int stateHash;

    void Start()
    {
        mining = FindAnyObjectByType<MiningController>();
        frontTilemap = FindAnyObjectByType<TileBreaker>().FrontTilemap;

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
        PlayBreakParticle(cell, magic ? magicBreakParticlePrefab : breakParticlePrefab);
    }

    //부서진 칸 중앙에 파티클을 하나 만들어 한 번 재생하고, 다 끝나면 지운다.
    //다이너마이트로 여러 칸이 동시에 부서지거나, 마법봉 애니메이션 한 번 동안 여러 칸을 캐도 칸마다 하나씩 나온다.
    void PlayBreakParticle(Vector3Int cell, GameObject prefab)
    {
        if (prefab == null) return;

        GameObject obj = Instantiate(prefab, frontTilemap.GetCellCenterWorld(cell), Quaternion.identity);
        ParticleSystem[] systems = obj.GetComponentsInChildren<ParticleSystem>();
        if (systems.Length == 0)
        {
            Destroy(obj, 2f); //파티클이 없는 프리팹이면 2초 뒤에 지운다
            return;
        }

        float maxLifetime = 0f;
        foreach (ParticleSystem ps in systems)
        {
            ParticleSystem.MainModule main = ps.main;
            main.loop = false; //반복 재생이면 끝나지 않으므로 한 번만 재생
            maxLifetime = Mathf.Max(maxLifetime, main.startDelay.constantMax + main.duration + main.startLifetime.constantMax);
            ps.Play(); //Play On Awake가 꺼져 있어도 재생되도록
        }
        StartCoroutine(DestroyWhenFinished(obj, systems, maxLifetime));
    }

    //파티클이 화면에서 모두 사라지면 바로 지운다. (Duration이 길어도 입자가 다 사라진 시점에 지움)
    //혹시 끝나지 않더라도 계산한 최대 수명이 지나면 지운다.
    System.Collections.IEnumerator DestroyWhenFinished(GameObject obj, ParticleSystem[] systems, float maxLifetime)
    {
        float elapsed = 0f;
        yield return null; //재생 첫 프레임에는 아직 입자가 없을 수 있으므로 한 프레임 기다린다

        while (obj != null && elapsed < maxLifetime)
        {
            bool alive = false;
            foreach (ParticleSystem ps in systems)
            {
                if (ps == null) continue;
                //방출이 아직 남아 있거나(시작 지연 포함) 화면에 입자가 남아 있으면 살아 있음
                if (ps.particleCount > 0 || (ps.isEmitting && ps.time < ps.main.startDelay.constantMax + EmissionEndTime(ps)))
                {
                    alive = true;
                    break;
                }
            }
            if (!alive) break;

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (obj != null) Destroy(obj);
    }

    //Burst만 쓰는 파티클은 마지막 Burst 시각 이후에는 더 나오지 않는다. 그 외에는 Duration 끝까지 방출.
    static float EmissionEndTime(ParticleSystem ps)
    {
        ParticleSystem.EmissionModule emission = ps.emission;
        bool hasRate = emission.rateOverTime.constantMax > 0f || emission.rateOverDistance.constantMax > 0f;
        if (hasRate || emission.burstCount == 0) return ps.main.duration;

        float last = 0f;
        for (int i = 0; i < emission.burstCount; i++)
        {
            ParticleSystem.Burst burst = emission.GetBurst(i);
            last = Mathf.Max(last, burst.time + burst.repeatInterval * Mathf.Max(0, burst.cycleCount - 1));
        }
        return last;
    }

    void Hide() { effect.SetActive(false); }

    //progress(0~1)에 해당하는 프레임으로 즉시 이동. 1이면 반복 클립에서 처음으로 돌아갈 수 있어 살짝 줄인다.
    void Apply(float progress)
    {
        animator.Play(stateHash, 0, Mathf.Clamp(progress, 0f, 0.999f));
        animator.Update(0f);
    }
}