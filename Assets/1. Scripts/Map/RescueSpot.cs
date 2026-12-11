using UnityEngine;

//조난 구조 후 플레이어를 내려놓는 지상 위치 (잔디밭). 빈 오브젝트에 붙여 원하는 위치에 둔다.
//GameManager가 구조 청구서 팝업을 넘긴 뒤 이 오브젝트 위치로 플레이어를 옮긴다.
//씬에 없으면 광산에서 나오는 동굴의 도착 지점(지상)으로 옮긴다.
public class RescueSpot : MonoBehaviour
{
    void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.3f);
    }
}
