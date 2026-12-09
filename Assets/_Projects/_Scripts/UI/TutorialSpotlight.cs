using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
internal sealed class TutorialSpotlight : MonoBehaviour
{
    private readonly List<Image> highlights = new List<Image>();
    private readonly List<SpriteRenderer> sources = new List<SpriteRenderer>();
    private RectTransform area;
    private Camera uiCamera;

    private void Awake()
    {
        area = (RectTransform)transform;
        Canvas root = GetComponentInParent<Canvas>().rootCanvas;
        uiCamera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        Image shade = CreateImage("Tutorial Shade");
        shade.color = new Color(0f, 0f, 0f, 0.48f);
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
    }

    internal void Focus(SpriteRenderer[] blockParts, SpriteRenderer[] doorParts)
    {
        sources.Clear();
        sources.AddRange(blockParts);
        sources.AddRange(doorParts);
        while (highlights.Count < sources.Count) highlights.Add(CreateImage("Tutorial Highlight"));
        for (int i = sources.Count; i < highlights.Count; i++) highlights[i].enabled = false;
        LateUpdate();
    }

    private void LateUpdate()
    {
        Camera world = Camera.main;
        if (world == null) return;
        for (int i = 0; i < sources.Count; i++)
        {
            SpriteRenderer source = sources[i];
            Image image = highlights[i];
            image.enabled = source != null && source.enabled && source.gameObject.activeInHierarchy && source.sprite != null;
            if (!image.enabled) continue;

            Bounds bounds = source.sprite.bounds;
            Vector3 flip = new Vector3(source.flipX ? -1f : 1f, source.flipY ? -1f : 1f, 1f);
            Transform art = source.transform;
            Vector3 center = art.TransformPoint(Vector3.Scale(bounds.center, flip));
            Vector2 position = Project(world, center);
            Vector2 right = Project(world, center + art.TransformVector(Vector3.right * bounds.size.x)) - position;
            Vector2 up = Project(world, center + art.TransformVector(Vector3.up * bounds.size.y)) - position;

            image.sprite = source.sprite;
            image.color = source.color;
            RectTransform rect = image.rectTransform;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(right.magnitude, up.magnitude);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(right.y, right.x) * Mathf.Rad2Deg);
            rect.localScale = flip;
        }
    }

    private Vector2 Project(Camera world, Vector3 point)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, world.WorldToScreenPoint(point), uiCamera,
            out Vector2 local);
        return local;
    }

    private Image CreateImage(string name)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.gameObject.layer = gameObject.layer;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.SetParent(area, false);
        rect.anchorMin = rect.anchorMax = area.pivot;
        return image;
    }
}
