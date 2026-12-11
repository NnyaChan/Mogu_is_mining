using UnityEngine;

//엔딩을 본 뒤(PlayerData.endingSeen) 배경을 바꾼다. 게임 씬이 열릴 때 한 번 정한다.
//엔딩 전 배경(타일맵 등)은 끄고 엔딩 후 배경을 켠다. 엔딩 전에는 반대로.
//엔딩은 밤 상점에서 보고 다음 날 씬이 다시 열리므로, 엔딩 다음 날부터 바뀐 배경이 보인다.
public class EndingBackground : MonoBehaviour
{
    [SerializeField] GameObject[] beforeEnding; //엔딩 전에만 켜 둘 오브젝트 (기존 배경 타일맵)
    [SerializeField] GameObject[] afterEnding;  //엔딩 후에만 켜 둘 오브젝트 (새 배경 타일맵)

    void Awake()
    {
        bool ended = GameManager.Instance != null && GameManager.Instance.Data.endingSeen;
        SetAll(beforeEnding, !ended);
        SetAll(afterEnding, ended);
        if (ended) Debug.Log("[엔딩] 엔딩 후 배경으로 전환");
    }

    static void SetAll(GameObject[] objects, bool active)
    {
        if (objects == null) return;
        foreach (GameObject o in objects)
        {
            if (o != null) o.SetActive(active);
        }
    }
}
