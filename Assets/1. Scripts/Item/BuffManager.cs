using UnityEngine;

//지속 효과 종류
public enum BuffType
{
    MiningSpeed, //에너지 음료: 채굴 속도 (채굴 시간 ÷ 배율)
    MoveSpeed    //커피: 이동 속도 (걷기 + 벽타기)
}

//시간제 아이템 효과(버프)의 남은 시간과 배율을 관리한다. (MainScene에 하나 둔다)
//다른 스크립트는 지금 배율만 물어본다 (효과가 없으면 1): MiningSpeedMultiplier → MiningController, MoveSpeedMultiplier → PlayerManager
//남은 시간은 하루 진행 중일 때만 줄고, 정산·암전 중에는 멈춘다. 저장하지 않으므로 다음 날(씬 재로드)에는 사라진다.
public class BuffManager : MonoBehaviour
{
    //BuffType 순서대로 남은 시간(초)과 배율
    readonly float[] timeLeft = new float[System.Enum.GetValues(typeof(BuffType)).Length];
    readonly float[] multipliers = new float[System.Enum.GetValues(typeof(BuffType)).Length];

    public float MiningSpeedMultiplier => GetMultiplier(BuffType.MiningSpeed);
    public float MoveSpeedMultiplier => GetMultiplier(BuffType.MoveSpeed);

    //효과가 없으면 1
    public float GetMultiplier(BuffType type)
    {
        int i = (int)type;
        return timeLeft[i] > 0f ? multipliers[i] : 1f;
    }

    //남은 시간(초). 효과가 없으면 0 (추후 버프 표시 UI용)
    public float GetTimeLeft(BuffType type)
    {
        return timeLeft[(int)type];
    }

    //효과를 건다. 이미 효과 중이면 배율은 그대로 두고 남은 시간에 지속시간을 더한다 (상한 없음).
    public void Add(BuffType type, float duration, float multiplier)
    {
        if (duration <= 0f) return;

        int i = (int)type;
        if (timeLeft[i] <= 0f) multipliers[i] = multiplier;
        timeLeft[i] += duration;
        Debug.Log($"[버프] {type} ×{multipliers[i]:0.##} (남은 시간 {timeLeft[i]:F1}초)");
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return; //정산·암전 중에는 멈춤

        for (int i = 0; i < timeLeft.Length; i++)
        {
            if (timeLeft[i] <= 0f) continue;
            timeLeft[i] = Mathf.Max(0f, timeLeft[i] - Time.deltaTime);
            if (timeLeft[i] <= 0f) Debug.Log($"[버프] {(BuffType)i} 효과 끝");
        }
    }
}
