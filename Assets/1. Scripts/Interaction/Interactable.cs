using UnityEngine;

//플레이어가 상호작용할 수 있는 오브젝트의 기반 클래스.
//타일맵은 그림만 담당하고, 이 컴포넌트를 트리거 콜라이더가 있는 빈 오브젝트에 붙여 판정 영역으로 쓴다.
public abstract class Interactable : MonoBehaviour
{
    [SerializeField] GameObject prompt; //플레이어가 범위 안에 있을 때 켜는 "E" 안내 오브젝트. 비우면 안내 없음

    //지금 상호작용할 수 있는지. false면 E키 안내도 뜨지 않는다.
    public virtual bool CanInteract => true;

    public abstract void Interact(PlayerManager player);

    //E키 안내 켜기/끄기. PlayerInteractor가 대상이 바뀔 때만 부른다.
    public void SetPromptVisible(bool visible)
    {
        if (prompt != null && prompt.activeSelf != visible) prompt.SetActive(visible);
    }

    void OnEnable()
    {
        SetPromptVisible(false); //씬 시작 시 안내는 꺼진 상태로 시작
    }

    void OnDisable()
    {
        SetPromptVisible(false);
    }
}
