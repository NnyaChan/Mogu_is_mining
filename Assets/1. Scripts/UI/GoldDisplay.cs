using TMPro;
using UnityEngine;

//하루(기상 ~ 취침) 동안 화면에 보이는 소지 골드 HUD. (In-game Gold Box 프리팹에 붙인다)
//GameManager는 씬을 다시 불러와도 남아 있어서 씬 안의 TMP를 직접 들고 있으면 참조가 끊긴다.
//그래서 텍스트 연결은 씬에 있는 이 컴포넌트가 맡고, 값은 GameManager.Instance.Data.money에서 읽는다.
//소지금은 낮에도 바뀔 수 있으므로(조난 구출비용, DebugMode) 값이 바뀔 때만 텍스트를 갱신한다.
//침대에서 잠들면(GameManager.IsNight) root를 끄고, 다음 날 씬이 다시 열리면 다시 보인다.
//밤의 정산·상점 화면은 각자 골드를 표시한다 (ShopUI.moneyText).
public class GoldDisplay : MonoBehaviour
{
    [SerializeField] TMP_Text goldText;           //소지금을 표시할 TMP 텍스트. 비워 두면 자식에서 찾는다
    [SerializeField] string format = "보유 골드: {0}G"; //표시 형식. {0} 자리에 소지금이 들어간다
    [Tooltip("잠들면 끌 오브젝트. 비워 두면 이 오브젝트(골드 박스 전체)를 끈다")]
    [SerializeField] GameObject root;

    int lastMoney = int.MinValue;

    void Awake()
    {
        if (goldText == null) goldText = GetComponentInChildren<TMP_Text>(true);
        if (goldText == null) Debug.LogWarning($"[골드 표시] {name}: 소지금을 표시할 TMP_Text가 없습니다.");
        if (root == null) root = gameObject;
    }

    void Start()
    {
        Refresh();
    }

    void Update()
    {
        Refresh();
    }

    void Refresh()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Data == null) return;

        //취침 후 밤 흐름에 들어가면 숨긴다 (씬 재로드 전까지 다시 켜지지 않는다)
        if (gm.IsNight)
        {
            if (root.activeSelf) root.SetActive(false);
            return;
        }

        int money = gm.Data.money;
        if (money == lastMoney || goldText == null) return;

        lastMoney = money;
        goldText.text = string.Format(format, money);
    }
}
