using UnityEngine;
using UnityEngine.UI;

// UI 연출 스크립트가 함께 쓰는 작은 도우미. 런타임에 만드는 연출용 Image는 클릭을 막지 않는다.
public static class UI_FXUtil
{
    /// 가운데 앵커의 Image를 만든다. size가 0이면 부모를 꽉 채운다.
    public static Image CreateImage(string name, Transform parent, Sprite sprite, Color color, Material material, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);

        if (size == Vector2.zero)
        {
            Stretch(rect);
        }
        else
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
        }

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.material = material;
        image.raycastTarget = false;
        return image;
    }

    /// 빈 RectTransform을 만든다. 부모를 꽉 채운다.
    public static RectTransform CreateLayer(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        Stretch(rect);
        return rect;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }

    public static void SetAlpha(Graphic graphic, float alpha)
    {
        if (graphic == null) return;

        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }

    public static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
