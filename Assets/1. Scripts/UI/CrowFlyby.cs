using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//암전 때 검은 화면 위를 왼쪽에서 오른쪽으로 가로질러 날아가는 까마귀. Crow 프리팹 루트에 붙인다.
//BlackoutFader가 완전히 암전된 뒤 만들고(Fly), 화면 오른쪽 밖으로 나갈 때까지(IsDone) 기다린다.
//Screen Space - Overlay Canvas는 모든 스프라이트보다 위에 그려지므로, 까마귀를 암전 이미지 위에 올리기 위해
//만들 때 SpriteRenderer를 같은 스프라이트의 UI Image로 바꿔 암전 이미지의 자식으로 넣는다.
//(Crow_Fly 애니메이션은 Transform 회전만 쓰므로 Image로 바꿔도 그대로 재생된다)
public class CrowFlyby : MonoBehaviour
{
    bool flying;
    float pixelsPerUnit; //월드 1유닛이 화면에서 몇 픽셀인지 (카메라 기준, 월드에서 보이던 크기 그대로 그리기 위함)
    float endX;

    public bool IsDone { get; private set; }

    //parent: 암전 이미지(Overlay Canvas 안). 그 마지막 자식으로 들어가 검은 화면 위에 그려진다.
    //cam: 크기를 맞출 기준 카메라 (orthographic)
    public void Fly(RectTransform parent, Camera cam)
    {
        //월드 기준(루트 위치 0, 크기 1)으로 스프라이트 전체 범위를 먼저 잰다
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        transform.localScale = Vector3.one;
        Bounds bounds = GetSpriteBounds();

        ConvertToUI(parent);

        pixelsPerUnit = Screen.height / (2f * cam.orthographicSize);
        RectTransform root = (RectTransform)transform;
        root.localScale = Vector3.one * (pixelsPerUnit / parent.lossyScale.x);

        //Overlay Canvas에서는 position이 곧 화면 픽셀 좌표다. 화면 왼쪽 밖, 세로 가운데에서 출발.
        float halfWidth = bounds.extents.x * pixelsPerUnit;
        float centerOffsetX = bounds.center.x * pixelsPerUnit; //루트 기준점과 그림 중심의 차이
        float centerOffsetY = bounds.center.y * pixelsPerUnit;
        root.position = new Vector3(-halfWidth - centerOffsetX, Screen.height * 0.5f - centerOffsetY, 0f);
        endX = Screen.width + halfWidth - centerOffsetX;

        flying = true;
    }

    void Update()
    {
        if (!flying) return;

        transform.position += Vector3.right * (8f * pixelsPerUnit * Time.unscaledDeltaTime); //이동 속도 8유닛/초. Fly 날갯짓에 맞춘 값
        if (transform.position.x >= endX)
        {
            flying = false;
            IsDone = true;
            gameObject.SetActive(false);
        }
    }

    //SpriteRenderer → UI Image. 크기/기준점은 스프라이트 그대로(유닛 단위), 앞뒤 순서는 sortingOrder를 형제 순서로 옮긴다.
    void ConvertToUI(RectTransform parent)
    {
        transform.SetParent(parent, false);
        ToRectTransform(transform);

        List<(SpriteRenderer renderer, int index)> parts = new List<(SpriteRenderer, int)>();
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++) parts.Add((renderers[i], i));
        parts.Sort((a, b) => a.renderer.sortingOrder != b.renderer.sortingOrder
            ? a.renderer.sortingOrder.CompareTo(b.renderer.sortingOrder)
            : a.index.CompareTo(b.index));

        foreach ((SpriteRenderer sr, int _) in parts)
        {
            Sprite sprite = sr.sprite;
            Color color = sr.color;
            bool flipX = sr.flipX, flipY = sr.flipY;
            GameObject go = sr.gameObject;
            DestroyImmediate(sr);

            RectTransform rt = ToRectTransform(go.transform);
            if (flipX || flipY)
            {
                Vector3 s = rt.localScale;
                rt.localScale = new Vector3(flipX ? -s.x : s.x, flipY ? -s.y : s.y, s.z);
            }
            rt.SetAsLastSibling(); //sortingOrder 낮은 것부터 차례로 맨 뒤로 → 높은 것이 앞에 그려진다

            Image image = go.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            image.sprite = sprite;
            if (sprite != null)
            {
                rt.sizeDelta = sprite.rect.size / sprite.pixelsPerUnit;
                rt.pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
            }
        }

        //Transform이 RectTransform으로 바뀌었으므로 애니메이션 대상을 다시 연결한다
        foreach (Animator animator in GetComponentsInChildren<Animator>(true))
        {
            animator.Rebind();
            animator.updateMode = AnimatorUpdateMode.UnscaledTime; //timeScale이 바뀌어도 날갯짓이 멈추지 않게
        }
    }

    //Transform을 RectTransform으로 바꾼다. 위치/회전/크기는 유지하고 기준은 부모 가운데로.
    static RectTransform ToRectTransform(Transform t)
    {
        if (t is RectTransform existing) return existing;

        Vector3 pos = t.localPosition;
        Quaternion rot = t.localRotation;
        Vector3 scale = t.localScale;

        RectTransform rt = t.gameObject.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;
        rt.localPosition = pos;
        rt.localRotation = rot;
        rt.localScale = scale;
        return rt;
    }

    Bounds GetSpriteBounds()
    {
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.zero);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }
}
