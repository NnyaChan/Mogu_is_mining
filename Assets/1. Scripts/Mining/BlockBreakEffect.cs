using UnityEngine;
using UnityEngine.Tilemaps;

//채굴 진행도에 맞춰 블록 위에 파괴 애니메이션(균열 등)을 보여준다.
//MiningController의 이벤트와 Progress만 읽고, 채굴 로직은 건드리지 않는다.
public class BlockBreakEffect : MonoBehaviour
{
    [SerializeField] GameObject effectPrefab; //Break_Animation 프리팹
    [Tooltip("비워두면 Animator의 기본 상태를 자동으로 사용. 동작하지 않으면 Animator 창의 상태 이름을 적을 것")]
    [SerializeField] string stateName = "";
    [Tooltip("블록이 부서지는 순간 그 칸에서 한 번 재생할 파티클 프리팹 (Effect). 비워두면 재생하지 않는다")]
    [SerializeField] GameObject breakParticlePrefab;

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
        PlayBreakParticle(cell);
    }

    //부서진 칸 중앙에 파티클을 하나 만들어 한 번 재생하고, 다 끝나면 지운다.
    //다이너마이트로 여러 칸이 동시에 부서져도 칸마다 하나씩 나온다.
    void PlayBreakParticle(Vector3Int cell)
    {
        if (breakParticlePrefab == null) return;

        GameObject obj = Instantiate(breakParticlePrefab, frontTilemap.GetCellCenterWorld(cell), Quaternion.identity);
        float lifetime = 0f;
        foreach (ParticleSystem ps in obj.GetComponentsInChildren<ParticleSystem>())
        {
            ParticleSystem.MainModule main = ps.main;
            lifetime = Mathf.Max(lifetime, main.startDelay.constantMax + main.duration + main.startLifetime.constantMax);
            ps.Play(); //Play On Awake가 꺼져 있어도 재생되도록
        }
        Destroy(obj, lifetime > 0f ? lifetime : 2f);
    }

    void Hide() { effect.SetActive(false); }

    //progress(0~1)에 해당하는 프레임으로 즉시 이동. 1이면 반복 클립에서 처음으로 돌아갈 수 있어 살짝 줄인다.
    void Apply(float progress)
    {
        animator.Play(stateHash, 0, Mathf.Clamp(progress, 0f, 0.999f));
        animator.Update(0f);
    }
}