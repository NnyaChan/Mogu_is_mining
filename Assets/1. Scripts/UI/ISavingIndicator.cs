using System.Collections;

//일차 종료 자동저장 중 "저장 중"을 띄우는 화면 (ShopUI. 정산 화면은 넘어가기 때 스스로 닫혀서 쓰지 않는다).
//GameManager는 저장 직전에 떠 있는 마지막 화면에 "저장 중"을 표시한다.
public interface ISavingIndicator
{
    IEnumerator ShowSaving(); //"저장 중"을 켜고 최소 표시 시간만큼 기다린다
    void HideSaving();
}
