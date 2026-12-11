using System.Collections;
using UnityEngine;

//한 번만 재생하고 스스로 사라지는 파티클 이펙트. Spawn으로 만들면 이 컴포넌트가 자동으로 붙는다 (프리팹에 미리 붙일 필요 없음).
//블록 파괴 파티클(BlockBreakEffect)과 다이너마이트 폭발 이펙트(DynamiteThrower)가 같이 쓴다.
//이펙트 오브젝트가 스스로 지우므로, 만든 쪽 오브젝트가 꺼지거나 사라져도 남지 않는다.
public class OneShotParticle : MonoBehaviour
{
    ParticleSystem[] systems;
    float maxLifetime;

    //prefab을 position에 만들고 한 번 재생한 뒤, 다 끝나면 지운다. prefab이 비어 있으면 null.
    //scale: 프리팹 크기에 곱할 배율 (1 = 그대로). 1이 아니면 자식 파티클까지 함께 커지도록 Scaling Mode를 Hierarchy로 바꾼다.
    public static GameObject Spawn(GameObject prefab, Vector3 position, float scale = 1f)
    {
        if (prefab == null) return null;

        GameObject obj = Instantiate(prefab, position, Quaternion.identity);
        if (!Mathf.Approximately(scale, 1f)) obj.transform.localScale *= scale;

        ParticleSystem[] systems = obj.GetComponentsInChildren<ParticleSystem>();
        if (systems.Length == 0)
        {
            Destroy(obj, 2f); //파티클이 없는 프리팹이면 2초 뒤에 지운다
            return obj;
        }

        float maxLifetime = 0f;
        foreach (ParticleSystem ps in systems)
        {
            ParticleSystem.MainModule main = ps.main;
            main.loop = false; //반복 재생이면 끝나지 않으므로 한 번만 재생
            if (!Mathf.Approximately(scale, 1f)) main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            maxLifetime = Mathf.Max(maxLifetime, main.startDelay.constantMax + main.duration + main.startLifetime.constantMax);
            ps.Play(); //Play On Awake가 꺼져 있어도 재생되도록
        }

        OneShotParticle self = obj.AddComponent<OneShotParticle>();
        self.systems = systems;
        self.maxLifetime = maxLifetime;
        return obj;
    }

    void Start()
    {
        StartCoroutine(DestroyWhenFinished());
    }

    //파티클이 화면에서 모두 사라지면 바로 지운다. (Duration이 길어도 입자가 다 사라진 시점에 지움)
    //혹시 끝나지 않더라도 계산한 최대 수명이 지나면 지운다.
    IEnumerator DestroyWhenFinished()
    {
        float elapsed = 0f;
        yield return null; //재생 첫 프레임에는 아직 입자가 없을 수 있으므로 한 프레임 기다린다

        while (elapsed < maxLifetime)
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

        Destroy(gameObject);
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
}
