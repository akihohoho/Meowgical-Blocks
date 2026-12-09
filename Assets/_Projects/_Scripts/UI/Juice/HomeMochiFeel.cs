using UnityEngine;
using UnityEngine.UI;

internal sealed class HomeMochiFeel : MonoBehaviour
{
    private Image eyes, halo, glint;
    private float nextBlink, blinkUntil, reactUntil;

    internal static HomeMochiFeel Bind(Transform mochi)
    {
        if (mochi.Find("Than") is not RectTransform body) return null;
        return body.gameObject.AddComponent<HomeMochiFeel>();
    }

    private void Awake()
    {
        Sprite blink = Resources.Load<Sprite>("UI/MochiBlink");
        if (blink != null)
        {
            eyes = CreateImage("Mochi Blink", blink, new Vector2(555f / 1488f, 1f - 662f / 1192f),
                new Vector2(935f / 1488f, 1f - 532f / 1192f));
            eyes.enabled = false;
        }

        Vector2 wand = new Vector2(1250f / 1488f, 1f - 292f / 1192f);
        halo = CreateImage("Wand Glow", ProceduralSprites.Glow,
            wand - new Vector2(0.125f, 0.155f), wand + new Vector2(0.125f, 0.155f));
        Vector2 highlight = wand + new Vector2(0.032f, 0.039f);
        glint = CreateImage("Wand Glint", ProceduralSprites.Sparkle,
            highlight - new Vector2(0.055f, 0.065f), highlight + new Vector2(0.055f, 0.065f));
    }

    private void OnEnable()
    {
        nextBlink = Time.unscaledTime + Random.Range(1.5f, 3f);
        blinkUntil = reactUntil = 0f;
    }

    internal void React()
    {
        float now = Time.unscaledTime;
        blinkUntil = now + 0.26f;
        reactUntil = now + 0.58f;
        nextBlink = now + Random.Range(2.8f, 4.6f);
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        if (now >= nextBlink)
        {
            blinkUntil = now + 0.16f;
            nextBlink = now + Random.Range(2.8f, 4.6f);
        }
        if (eyes != null) eyes.enabled = now < blinkUntil;

        float react = Mathf.Clamp01((reactUntil - now) / 0.58f);
        float shimmer = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(now * 4.8f), 5f);
        halo.color = new Color(1f, 0.76f, 0.26f, 0.34f + shimmer * 0.14f + react * 0.36f);
        halo.rectTransform.localScale = Vector3.one * (0.95f + shimmer * 0.15f + react * 0.3f);
        glint.color = new Color(1f, 1f, 0.78f, 0.12f + shimmer * 0.56f + react * 0.3f);
        glint.rectTransform.localRotation = Quaternion.Euler(0f, 0f, now * 28f);
        glint.rectTransform.localScale = Vector3.one * (0.65f + shimmer * 0.35f + react * 0.45f);
    }

    private Image CreateImage(string label, Sprite sprite, Vector2 min, Vector2 max)
    {
        var image = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.gameObject.layer = gameObject.layer;
        RectTransform rect = image.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }
}
