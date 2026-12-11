using UnityEngine;
using UnityEngine.InputSystem;

//상호작용 키를 누르면 플레이어 주변의 상호작용 오브젝트를 찾아 실행한다.
//범위 안의 대상에는 매 프레임 E키 안내를 켜고, 대상이 바뀌거나 벗어나면 끈다.
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] PlayerManager player;
    [SerializeField] LayerMask interactableLayer;  //상호작용 판정 영역의 레이어
    [SerializeField] float interactRadius = 0.5f;  //플레이어 위치에서 상호작용 영역을 찾는 반경

    Interactable current; //지금 E키 안내가 켜져 있는 대상

    void Awake()
    {
        if (player == null) player = GetComponent<PlayerManager>();
    }

    void Update()
    {
        Interactable target = FindTarget();
        if (target == current) return; //대상이 그대로면 아무것도 하지 않는다 (SetActive를 매 프레임 부르지 않음)

        if (current != null) current.SetPromptVisible(false);
        if (target != null) target.SetPromptVisible(true);
        current = target;
    }

    void OnDisable()
    {
        if (current != null) current.SetPromptVisible(false);
        current = null;
    }

    public void Interact(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        Interactable target = FindTarget();
        if (target != null) target.Interact(player);
    }

    //지금 상호작용할 대상. 안내 표시와 E키 실행이 같은 판정을 쓰도록 한 곳에서 찾는다.
    Interactable FindTarget()
    {
        if (player.InputLocked || player.IsThrowing || player.IsClimbJumping) return null; //다이너마이트 던지는 중·벽타기 점프 중에는 동굴 이동 등 불가

        Collider2D hit = Physics2D.OverlapCircle(transform.position, interactRadius, interactableLayer);
        if (hit != null && hit.TryGetComponent(out Interactable interactable) && interactable.CanInteract) return interactable;
        return null;
    }
}
