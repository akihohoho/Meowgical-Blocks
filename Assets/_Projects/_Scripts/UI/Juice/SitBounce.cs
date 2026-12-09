using UnityEngine;
using UnityEngine.UI;

// Nhún kiểu "đang ngồi": bẹp xuống rồi giãn lên, đáy luôn đứng yên. Dùng cho mèo Mochi ngồi trên gối.
// Ảnh mèo và gối là 1 ảnh liền, nên khi splitAt > 0 script tách ảnh làm 2 phần bằng RectMask2D:
//  - phần dưới đường cắt (gối) đứng yên
//  - phần trên đường cắt (mèo) nhún, lấy đường cắt làm tâm co giãn nên chỗ nối không bị hở
[RequireComponent(typeof(RectTransform))]
public class SitBounce : MonoBehaviour
{
    [SerializeField] private float squash = 0.04f;   // Bẹp/giãn bao nhiêu (0.04 = 4%)
    [SerializeField] private float speed = 0.9f;     // Số lần nhún mỗi giây
    [SerializeField] private float pause = 0.6f;     // Nghỉ giữa các lần nhún (giây), để không nhún liên tục

    [Tooltip("Vị trí đường cắt tính từ đáy ảnh (0..1). 0 = nhún cả ảnh")]
    [SerializeField] private float splitAt = 0f;

    private RectTransform target;     // Phần được nhún
    private Vector3 baseScale;
    private Vector2 basePos;
    private float hopStarted = float.NegativeInfinity;

    public void Hop()
    {
        if (Time.unscaledTime - hopStarted >= 0.4f) hopStarted = Time.unscaledTime;
    }

    private void Awake()
    {
        target = (RectTransform)transform;
        if (splitAt > 0f) target = Split();
    }

    private void OnEnable()
    {
        baseScale = target.localScale;
        basePos = target.anchoredPosition;
    }

    private void OnDisable()
    {
        hopStarted = float.NegativeInfinity;
        target.localScale = baseScale;
        target.anchoredPosition = basePos;
    }

    private void Update()
    {
        // Một chu kỳ = 1 lần nhún + 1 khoảng nghỉ
        float cycle = 1f / speed + pause;
        float t = Time.unscaledTime % cycle;
        float k = t < 1f / speed ? Mathf.Sin(t * speed * Mathf.PI * 2f) : 0f;
        float hop = Mathf.Clamp01((Time.unscaledTime - hopStarted) / 0.4f);

        // k < 0: bẹp xuống, k > 0: giãn lên. Khi tách ảnh thì không bóp ngang, để chỗ nối 2 phần khớp nhau
        float sy = 1f + squash * k + 0.085f * Mathf.Sin(hop * Mathf.PI);
        float sx = splitAt > 0f ? 1f : 1f - squash * 0.6f * k;
        target.localScale = new Vector3(baseScale.x * sx, baseScale.y * sy, baseScale.z);

        // Không tách ảnh: giữ đáy cố định bằng cách dịch lên phần chiều cao tăng thêm phía dưới pivot.
        // Có tách ảnh: pivot đã nằm đúng đường cắt nên không cần dịch
        if (splitAt <= 0f)
        {
            float height = target.rect.height * baseScale.y;
            target.anchoredPosition = basePos + Vector2.up * (height * (sy - 1f) * target.pivot.y);
        }
    }

    // Tạo 2 vùng che (RectMask2D), mỗi vùng chứa 1 bản sao của ảnh gốc, rồi ẩn ảnh gốc
    private RectTransform Split()
    {
        var source = GetComponent<Image>();
        const float overlap = 0.003f; // Hai vùng chồng nhau 1 chút để không lộ khe

        CreatePart("Still", 0f, splitAt + overlap, source);
        RectTransform top = CreatePart("Bounce", splitAt, 1f, source);
        top.pivot = new Vector2(0.5f, splitAt);   // Tâm co giãn nằm trên đường cắt

        source.enabled = false;
        return top;
    }

    // Vùng che chiếm từ minY đến maxY (theo tỉ lệ chiều cao), ảnh bên trong vẫn phủ đúng toàn bộ khung gốc
    private RectTransform CreatePart(string name, float minY, float maxY, Image source)
    {
        var mask = new GameObject(name, typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        mask.gameObject.layer = gameObject.layer;
        mask.SetParent(transform, false);
        mask.anchorMin = new Vector2(0f, minY);
        mask.anchorMax = new Vector2(1f, maxY);
        mask.offsetMin = mask.offsetMax = Vector2.zero;

        var image = new GameObject("Image", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.gameObject.layer = gameObject.layer;
        image.sprite = source.sprite;
        image.color = source.color;
        image.preserveAspect = source.preserveAspect;
        image.raycastTarget = false;

        var rect = image.rectTransform;
        rect.SetParent(mask, false);
        float h = maxY - minY;
        rect.anchorMin = new Vector2(0f, -minY / h);
        rect.anchorMax = new Vector2(1f, (1f - minY) / h);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
}
