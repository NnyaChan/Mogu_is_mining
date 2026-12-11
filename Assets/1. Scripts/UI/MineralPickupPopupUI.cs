using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//획득 광물 팝업 한 개. (Mineral Acquisition 프리팹 루트에 붙인다)
//MineralPickupFeed가 만들고 재사용한다. 컨테이너 아래쪽에서 위로 올라가며 나타났다가 사라지고, 끝나면 꺼진다.
//클릭을 가로채지 않도록 Image·글자의 Raycast Target과 CanvasGroup의 blocksRaycasts를 코드에서 끈다.
[RequireComponent(typeof(CanvasGroup))]
public class MineralPickupPopupUI : MonoBehaviour
{
    [Header("표시")]
    [SerializeField] Image iconImage;   //광물 아이콘을 넣을 Image (프리팹 루트의 Image)
    [SerializeField] TMP_Text countText; //획득 수량 (예: + 1)
    [SerializeField] string countFormat = "+ {0}"; //{0} 자리에 수량

    public BlockType Type { get; private set; }
    public int Count { get; private set; }
    public float Elapsed { get; private set; } //시작 후 지난 시간(초)
    public bool IsPlaying => gameObject.activeSelf;
    public float RisenDistance => rect != null ? rect.anchoredPosition.y : 0f; //시작 위치에서 올라간 거리(px). Feed가 다음 팝업을 띄울 때 본다

    public event Action<MineralPickupPopupUI> Finished; //다 올라가서 꺼질 때

    RectTransform rect;
    CanvasGroup group;
    float rise, duration, fadeIn, fadeOut;

    void Awake()
    {
        rect = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        if (iconImage != null) iconImage.raycastTarget = false;
        if (countText != null) countText.raycastTarget = false;

        //컨테이너의 아래 가운데를 기준으로 올라간다
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
    }

    //팝업 시작. Feed가 값을 넘겨준다.
    public void Play(BlockType type, int count, Sprite icon, float riseDistance, float riseSeconds, float fadeInSeconds, float fadeOutSeconds)
    {
        Type = type;
        Count = Mathf.Max(1, count);
        Elapsed = 0f;
        rise = riseDistance;
        duration = Mathf.Max(0.01f, riseSeconds);
        fadeIn = fadeInSeconds;
        fadeOut = fadeOutSeconds;

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.enabled = icon != null; //아이콘이 비어 있으면 흰 사각형 대신 숨긴다
            iconImage.preserveAspect = true;
        }
        RefreshCount();

        gameObject.SetActive(true);
        rect.SetAsLastSibling(); //새 팝업이 위에 그려지도록
        Apply();
    }

    //같은 종류를 또 캤을 때 수량만 올린다.
    public void AddCount()
    {
        Count++;
        RefreshCount();
    }

    //재생 중 즉시 끈다 (최대 개수를 넘어 가장 오래된 것을 지울 때).
    public void Stop()
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        Finished?.Invoke(this);
    }

    void Update()
    {
        Elapsed += Time.deltaTime; //일시정지(timeScale 0) 중에는 멈춘다
        if (Elapsed >= duration)
        {
            Stop();
            return;
        }
        Apply();
    }

    //지난 시간에 맞춰 위치와 투명도를 정한다.
    void Apply()
    {
        float p = Mathf.Clamp01(Elapsed / duration);
        float eased = 1f - (1f - p) * (1f - p); //처음엔 빠르게, 끝으로 갈수록 느리게
        rect.anchoredPosition = new Vector2(0f, rise * eased);

        float alphaIn = fadeIn > 0f ? Elapsed / fadeIn : 1f;
        float alphaOut = fadeOut > 0f ? (duration - Elapsed) / fadeOut : 1f;
        group.alpha = Mathf.Clamp01(Mathf.Min(alphaIn, alphaOut));
    }

    void RefreshCount()
    {
        if (countText != null) countText.text = string.Format(countFormat, Count);
    }
}
