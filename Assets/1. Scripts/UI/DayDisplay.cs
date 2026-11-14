using TMPro;
using UnityEngine;

//현재 일차를 HUD 텍스트로 보여준다.
//GameManager는 씬을 다시 불러와도 남아 있어서 씬 안의 TMP를 직접 들고 있으면 참조가 끊긴다.
//그래서 텍스트 연결은 씬에 있는 이 컴포넌트가 맡고, 값은 GameManager.Instance.Day에서 읽는다.
public class DayDisplay : MonoBehaviour
{
    [SerializeField] TMP_Text dayText;         //일차를 표시할 TMP 텍스트
    [SerializeField] string format = "{0}일차"; //표시 형식. {0} 자리에 일차 숫자가 들어간다

    int lastDay = -1;

    void Start()
    {
        Refresh();
    }

    //DebugMode에서 일차를 바꿔도 바로 반영되도록 값이 바뀔 때만 텍스트를 갱신한다.
    void Update()
    {
        Refresh();
    }

    void Refresh()
    {
        if (dayText == null || GameManager.Instance == null) return;

        int day = GameManager.Instance.Day;
        if (day == lastDay) return;

        lastDay = day;
        dayText.text = string.Format(format, day);
    }
}
