using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

//방치 시 타이틀 복귀: 게임 씬(MainScene)에서 일정 시간 아무 입력이 없으면 시작 화면으로 돌아간다.
//정산 화면/암전 중에도 시간을 센다. 그날 진행(광물, 정산 결과)은 저장하지 않고 버린다. (GameManager.ReturnToTitle)
//저장 실패 팝업(SaveFailPopup)이 떠 있는 동안은 시간을 세지 않는다. (다시 시도를 기다리는 중에 진행을 버리지 않도록)
//시작 컷신 재생 중에도 세지 않는다.
//디버그 세션(DebugMode를 한 번이라도 켠 실행)에서는 동작하지 않는다.
//게임 씬의 아무 오브젝트에 붙인다. 씬 오브젝트라서 타이틀에서는 존재하지 않는다.
public class IdleReturnToTitle : MonoBehaviour
{
    [SerializeField, Min(1f)] float idleSeconds = 60f; //이 시간(실제 초) 동안 입력이 없으면 타이틀로

    float idle;     //마지막 입력 이후 지난 시간
    bool returning; //중복 호출 방지

    void Update()
    {
        if (returning) return;

        GameManager gm = GameManager.Instance;
        if (gm == null || gm.IsDebugSession || gm.State == GameState.Cutscene || SaveFailPopup.IsAnyOpen || AnyInput())
        {
            idle = 0f;
            return;
        }

        idle += Time.unscaledDeltaTime; //timeScale과 무관하게 실제 시간으로 센다
        if (idle >= idleSeconds)
        {
            returning = true;
            Debug.Log($"[방치] {idleSeconds:F0}초 동안 입력이 없어 타이틀로 돌아갑니다. (오늘 진행은 저장하지 않음)");
            gm.ReturnToTitle();
        }
    }

    //키보드/마우스/게임패드 중 하나라도 입력이 있는가 (누르고 있는 것, 마우스 이동·휠 포함)
    static bool AnyInput()
    {
        Keyboard k = Keyboard.current;
        if (k != null && k.anyKey.isPressed) return true;

        Mouse m = Mouse.current;
        if (m != null)
        {
            if (m.delta.ReadValue() != Vector2.zero || m.scroll.ReadValue() != Vector2.zero) return true;
            if (m.leftButton.isPressed || m.rightButton.isPressed || m.middleButton.isPressed) return true;
        }

        Gamepad g = Gamepad.current;
        if (g != null)
        {
            //버튼, 트리거, 스틱 방향(위/아래/좌/우)이 모두 ButtonControl이다
            foreach (InputControl c in g.allControls)
            {
                if (c is ButtonControl b && b.isPressed) return true;
            }
        }
        return false;
    }
}
