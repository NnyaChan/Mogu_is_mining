using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//암전 때 검은 화면 위를 오른쪽에서 왼쪽으로 가로질러 날아가는 까마귀. Crow 프리팹 루트에 붙인다.
//BlackoutFader가 완전히 암전된 뒤 만들고(Fly), 화면 왼쪽 밖으로 나갈 때까지(IsDone) 기다린다.
//Screen Space - Overlay Canvas는 모든 스프라이트보다 위에 그려지므로, 까마귀를 암전 이미지 위에 올리기 위해
//만들 때 SpriteRenderer를 같은 스프라이트의 UI Image로 바꿔 암전 이미지의 자식으로 넣는다.
//(프리팹 부품이 이미 UI Image면 그대로 쓴다. Crow_Fly 애니메이션은 Transform 회전만 쓰므로 Image로 바꿔도 그대로 재생된다)
public class CrowFlyby : MonoBehaviour
{
    //이동 속도 (월드 유닛/초). 까마귀 그림이 약 3.5배 커져서 예전 8유닛/초로는 날갯짓에 비해 느려 보이므로 크기 비율만큼 올린 값
    [SerializeField] float flySpeed = 28f;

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

        //Overlay Canvas에서는 position이 곧 화면 픽셀 좌표다. 화면 오른쪽 밖, 세로 가운데에서 출발.
        float halfWidth = bounds.extents.x * pixelsPerUnit;
        float centerOffsetX = bounds.center.x * pixelsPerUnit; //루트 기준점과 그림 중심의 차이
        float centerOffsetY = bounds.center.y * pixelsPerUnit;
        root.position = new Vector3(Screen.width + halfWidth - centerOffsetX, Screen.height * 0.5f - centerOffsetY, 0f);
        endX = -halfWidth - centerOffsetX;

        flying = true;
    }

    void Update()
    {
        if (!flying) return;
        transform.position += Vector3.left * (flySpeed * pixelsPerUnit * Time.unscaledDeltaTime);
    }

    //애니메이션(회전, 꼬리 켜고 끄기)이 반영된 뒤 판정한다.
    //기준점이 endX를 지났고, 지금 그려지는 모든 부품의 오른쪽 끝도 화면 왼쪽 밖(0 이하)이면 끝.
    void LateUpdate()
    {
        if (!flying) return;
        if (transform.position.x > endX) return;
        if (GetVisibleRightEdge() > 0f) return;

        flying = false;
        IsDone = true;
        gameObject.SetActive(false);
    }

    //켜져 있는 UI Image 부품들의 화면 오른쪽 끝(픽셀). Overlay Canvas라 월드 좌표가 곧 화면 픽셀이다
    float GetVisibleRightEdge()
    {
        float right = float.NegativeInfinity;
        Vector3[] corners = new Vector3[4];
        foreach (Image image in GetComponentsInChildren<Image>())
        {
            if (!image.enabled || image.sprite == null) continue;
            image.rectTransform.GetWorldCorners(corners);
            foreach (Vector3 c in corners) right = Mathf.Max(right, c.x);
        }
        return right;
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

        //프리팹에 처음부터 들어 있던 Image도 클릭을 막지 않게
        foreach (Image image in GetComponentsInChildren<Image>(true)) image.raycastTarget = false;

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

    //SpriteRenderer 부품과 UI Image 부품(크기는 유닛 단위)을 모두 포함한 전체 범위.
    //범위를 못 재면 화면 끝에서 반쯤 보인 채 나타나고 사라지며, 세로 가운데도 맞지 않는다.
    //꺼져 있는 부품(애니메이션이 켜고 끄는 꼬리 Crow_Trail 등)도 포함한다.
    Bounds GetSpriteBounds()
    {
        bool hasAny = false;
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);

        Vector3[] corners = new Vector3[4];
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null) continue;
            //꺼진 오브젝트의 sr.bounds는 비어 있으므로 스프라이트 범위를 직접 월드로 옮긴다
            Bounds local = sr.sprite.bounds;
            Vector3 min = local.min, max = local.max;
            if (sr.flipX) { float t = min.x; min.x = -max.x; max.x = -t; }
            if (sr.flipY) { float t = min.y; min.y = -max.y; max.y = -t; }
            corners[0] = new Vector3(min.x, min.y); corners[1] = new Vector3(min.x, max.y);
            corners[2] = new Vector3(max.x, max.y); corners[3] = new Vector3(max.x, min.y);
            foreach (Vector3 lc in corners)
            {
                Vector3 c = sr.transform.TransformPoint(lc);
                if (!hasAny) { bounds = new Bounds(c, Vector3.zero); hasAny = true; }
                else bounds.Encapsulate(c);
            }
        }

        foreach (Image image in GetComponentsInChildren<Image>(true))
        {
            image.rectTransform.GetWorldCorners(corners);
            foreach (Vector3 c in corners)
            {
                if (!hasAny) { bounds = new Bounds(c, Vector3.zero); hasAny = true; }
                else bounds.Encapsulate(c);
            }
        }
        return bounds;
    }
}
