using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Hạt bay trong UI (Canvas): sparkle lấp lánh quanh ngôi sao, bong bóng bay lên từ vạc...
// Particle System bình thường không vẽ lên Canvas Screen Space Overlay, nên tự làm bằng các Image nhỏ.
// Hạt được tạo sẵn một lần (pool) rồi dùng lại, không Instantiate/Destroy liên tục.
[RequireComponent(typeof(RectTransform))]
public class UIParticleEmitter : MonoBehaviour
{
    public enum Shape { Sparkle, Bubble }

    [SerializeField] private Shape shape = Shape.Sparkle;
    [SerializeField] private Sprite sprite;                 // Để trống thì tự vẽ hình theo Shape
    [SerializeField] private Color color = Color.white;

    [Header("Chỗ phát (theo tỉ lệ khung của object, 0..1)")]
    [SerializeField] private Vector2 emitPoint = new Vector2(0.5f, 0.5f);
    [SerializeField] private Vector2 emitSpread = new Vector2(0.1f, 0.05f);

    [Header("Số lượng và thời gian sống")]
    [SerializeField] private float rate = 3f;               // Số hạt mỗi giây
    [SerializeField] private int maxParticles = 20;
    [SerializeField] private Vector2 lifetime = new Vector2(1f, 1.6f);

    [Header("Chuyển động (px/giây)")]
    [SerializeField] private Vector2 velocityMin = new Vector2(-30f, 20f);
    [SerializeField] private Vector2 velocityMax = new Vector2(30f, 60f);
    [SerializeField] private float gravity = 0f;            // Âm = bay lên nhanh dần
    [SerializeField] private float wobble = 0f;             // Lắc ngang (px), hợp cho bong bóng

    [Header("Kích thước (px)")]
    [SerializeField] private Vector2 size = new Vector2(14f, 26f);
    [SerializeField] private bool twinkle = true;           // Lấp lánh: to nhỏ liên tục
    [SerializeField] private float spin = 90f;              // Độ/giây

    private class Particle
    {
        public RectTransform rect;
        public Image image;
        public Vector2 velocity;
        public float age, life, size, phase;
    }

    private readonly List<Particle> pool = new List<Particle>();
    private RectTransform area;
    private RectTransform container;
    private float spawnTimer;
    private float rimCurve;

    internal static void AddRimBubbles(RectTransform cauldron)
    {
        var obj = new GameObject("Cauldron Rim Bubbles", typeof(RectTransform));
        obj.SetActive(false);
        obj.layer = cauldron.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(cauldron, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var emitter = obj.AddComponent<UIParticleEmitter>();
        emitter.shape = Shape.Bubble;
        emitter.color = new Color32(156, 247, 198, 230);
        emitter.emitPoint = new Vector2(0.5f, 0.60f);
        emitter.emitSpread = new Vector2(0.38f, 0.018f);
        emitter.rimCurve = 0.11f;
        emitter.rate = 4.5f;
        emitter.maxParticles = 12;
        emitter.lifetime = new Vector2(0.38f, 0.82f);
        emitter.velocityMin = new Vector2(-9f, 9f);
        emitter.velocityMax = new Vector2(9f, 40f);
        emitter.wobble = 1.5f;
        emitter.size = new Vector2(9f, 18f);
        emitter.spin = 0f;
        emitter.twinkle = false;
        obj.SetActive(true);
    }

    private void Awake()
    {
        area = (RectTransform)transform;
        if (sprite == null) sprite = shape == Shape.Bubble ? ProceduralSprites.Bubble : ProceduralSprites.Sparkle;

        // Gom hạt vào 1 object con, đặt cuối danh sách để vẽ đè lên hình
        container = new GameObject("Particles", typeof(RectTransform)).GetComponent<RectTransform>();
        container.gameObject.layer = gameObject.layer;
        container.SetParent(transform, false);
        container.anchorMin = Vector2.zero;
        container.anchorMax = Vector2.one;
        container.offsetMin = container.offsetMax = Vector2.zero;

        for (int i = 0; i < maxParticles; i++)
        {
            var go = new GameObject("p", typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            go.transform.SetParent(container, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;  // Không chặn click của nút bên dưới
            go.SetActive(false);
            pool.Add(new Particle { rect = (RectTransform)go.transform, image = img });
        }
    }

    private void Start()
    {
        // Script khác (vd SitBounce) có thể tạo thêm object con trong Awake, nên đưa hạt lên trên cùng để không bị che
        container.SetAsLastSibling();
    }

    private void OnDisable()
    {
        foreach (var p in pool) p.rect.gameObject.SetActive(false);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        spawnTimer += dt * rate;
        while (spawnTimer >= 1f)
        {
            spawnTimer -= 1f;
            Spawn();
        }

        foreach (var p in pool)
        {
            if (!p.rect.gameObject.activeSelf) continue;
            p.age += dt;
            if (p.age >= p.life)
            {
                p.rect.gameObject.SetActive(false);
                continue;
            }

            float k = p.age / p.life;                               // 0..1 trong vòng đời
            p.velocity.y -= gravity * dt;
            Vector2 pos = p.rect.anchoredPosition + p.velocity * dt;
            if (wobble > 0f) pos.x += Mathf.Cos(p.age * 6f + p.phase) * wobble * dt * 6f;
            p.rect.anchoredPosition = pos;

            // Hiện nhanh lúc đầu, mờ dần lúc cuối
            float alpha = Mathf.Min(1f, k * 6f) * (1f - Mathf.Clamp01((k - 0.6f) / 0.4f));
            var c = color; c.a *= alpha;
            p.image.color = c;

            float s = p.size;
            if (twinkle) s *= 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(p.age * 8f + p.phase));
            if (shape == Shape.Bubble) s *= Mathf.Lerp(0.65f, 1.2f, k);
            p.rect.sizeDelta = new Vector2(s, s);
            p.rect.localRotation = Quaternion.Euler(0f, 0f, p.phase * 57f + spin * p.age);
        }
    }

    private void Spawn()
    {
        Particle p = pool.Find(x => !x.rect.gameObject.activeSelf);
        if (p == null) return;

        // Vị trí phát tính theo khung của object (emitPoint 0..1), đổi sang toạ độ trong container
        Rect r = area.rect;
        Vector2 n = emitPoint + new Vector2(Random.Range(-emitSpread.x, emitSpread.x), Random.Range(-emitSpread.y, emitSpread.y));
        n.y += rimCurve * Mathf.Pow((n.x - 0.5f) * 2f, 2f);
        Vector2 local = new Vector2(r.xMin + r.width * n.x, r.yMin + r.height * n.y);

        p.rect.anchorMin = p.rect.anchorMax = new Vector2(0.5f, 0.5f);
        p.rect.anchoredPosition = local - (Vector2)container.rect.center;
        p.velocity = new Vector2(Random.Range(velocityMin.x, velocityMax.x), Random.Range(velocityMin.y, velocityMax.y));
        p.age = 0f;
        p.life = Random.Range(lifetime.x, lifetime.y);
        p.size = Random.Range(size.x, size.y);
        p.phase = Random.Range(0f, 6.28f);
        p.image.color = Color.clear;
        p.rect.SetAsLastSibling();
        p.rect.gameObject.SetActive(true);
    }
}
