using UnityEngine;

// Tai mèo giật nhẹ như mèo thật: chờ một lúc ngẫu nhiên rồi hất tai ra ngoài, bật về, nảy lại một nhịp nhỏ.
// Gắn lên ảnh từng cái tai (pivot đặt ở chân tai). Hai tai có bộ đếm riêng nên không giật cùng lúc.
// Dùng thời gian unscaled để vẫn chạy khi game đang Pause (timeScale = 0).
[RequireComponent(typeof(RectTransform))]
public class EarTwitch : MonoBehaviour
{
    [SerializeField] private float angle = 24f;          // Góc hất tai tối đa (độ)
    [SerializeField] private float duration = 0.5f;     // Một lần giật kéo dài bao lâu (giây)
    [SerializeField] private float popScale = 0.14f;     // Tai dài ra thêm bao nhiêu lúc giật (0.14 = 14%)
    [SerializeField] private float minWait = 1.5f;       // Nghỉ ngắn nhất giữa hai lần giật
    [SerializeField] private float maxWait = 4f;         // Nghỉ dài nhất
    [Range(0f, 1f)]
    [SerializeField] private float doubleChance = 0.35f; // Xác suất giật liền 2 lần ("nảy nảy")
    [Tooltip("1 = tai trái (hất sang trái), -1 = tai phải (hất sang phải)")]
    [SerializeField] private float outward = 1f;

    private RectTransform rt;
    private Quaternion baseRot;
    private Vector3 baseScale;
    private float startTime = -1f;   // Lúc bắt đầu lần giật hiện tại, -1 = đang nghỉ
    private float nextTime;          // Lúc bắt đầu lần giật kế tiếp

    private void Awake() => rt = (RectTransform)transform;

    private void OnEnable()
    {
        baseRot = rt.localRotation;
        baseScale = rt.localScale;
        nextTime = Time.unscaledTime + Random.Range(0.3f, maxWait);
    }

    private void OnDisable()
    {
        rt.localRotation = baseRot;
        rt.localScale = baseScale;
    }

    private void Update()
    {
        float now = Time.unscaledTime;

        if (startTime < 0f)
        {
            if (now < nextTime) return;
            startTime = now;
        }

        float t = (now - startTime) / duration;
        if (t >= 1f)
        {
            rt.localRotation = baseRot;
            rt.localScale = baseScale;
            startTime = -1f;
            // Thỉnh thoảng giật thêm một lần ngay sau đó, còn lại thì nghỉ lâu
            nextTime = now + (Random.value < doubleChance ? 0.08f : Random.Range(minWait, maxWait));
            return;
        }

        // Dao động tắt dần: hất ra, bật về quá một chút, rồi đứng yên (1.5 chu kỳ sin, biên độ giảm theo (1-t)^2)
        float fade = (1f - t) * (1f - t);
        float k = Mathf.Sin(t * Mathf.PI * 3f) * fade;
        rt.localRotation = baseRot * Quaternion.Euler(0f, 0f, outward * angle * k);

        // Tai dài ra một chút ở nửa đầu cú giật để thấy rõ là "nảy"
        float pop = 1f + popScale * Mathf.Sin(t * Mathf.PI) * (1f - t);
        rt.localScale = new Vector3(baseScale.x, baseScale.y * pop, baseScale.z);
    }
}
