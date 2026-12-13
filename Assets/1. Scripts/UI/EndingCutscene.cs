//엔딩 컷신 (엔딩 아이템 "운석 파괴"를 상점에서 산 즉시 재생). ShopUI가 찾아서 Play를 기다린다.
//재생 방식과 인스펙터 연결은 CutscenePlayer 참고.
//컷신과 검은 화면은 끄지 않고 그대로 두며, 저장 후 씬 재로드로 사라진다 (새 일차는 밝은 화면에서 시작).
public class EndingCutscene : CutscenePlayer
{
    protected override string LogTag => "엔딩";

    void Reset() { stateName = "End"; } //컴포넌트를 처음 붙일 때의 기본값
}
