using UnityEngine;

// Chuyển động "sống" lặp lại cho đồ vật đứng yên: nhún lên xuống, thở (phình nhẹ), lắc lư
// Đặt giá trị = 0 để tắt từng kiểu. Ví dụ: mèo Mochi chỉ thở, vạc phép nhún, nút Play thở
public class IdleFloat : MonoBehaviour
{
    [Header("Nhún lên xuống")]
    [SerializeField] private float bobHeight = 0f;      // Biên độ (px)
    [SerializeField] private float bobSpeed = 1.5f;     // Số chu kỳ mỗi giây

    [Header("Thở (phình nhẹ)")]
    [SerializeField] private float breathe = 0f;        // 0.04 = phình thêm 4%
    [SerializeField] private float breatheSpeed = 1f;

    [Header("Lắc lư")]
    [SerializeField] private float swingAngle = 0f;     // Độ
    [SerializeField] private float swingSpeed = 0.8f;

    [SerializeField] private bool randomPhase = true;   // Mỗi đồ vật lệch nhịp nhau cho tự nhiên

    // Lưu phần lệch của riêng script này rồi trừ ra trước khi cộng phần mới,
    // nhờ vậy chạy chung được với script khác cũng đổi vị trí/scale (vd ButtonBounce)
    private Vector3 lastOffset;
    private float lastScale = 1f;
    private float lastAngle;
    private float phase;

    private void OnEnable()
    {
        phase = randomPhase ? Random.Range(0f, 10f) : 0f;
    }

    private void OnDisable()
    {
        transform.localPosition -= lastOffset;
        transform.localScale /= lastScale;
        transform.localRotation *= Quaternion.Euler(0f, 0f, -lastAngle);
        lastOffset = Vector3.zero; lastScale = 1f; lastAngle = 0f;
    }

    private void Update()
    {
        float t = Time.unscaledTime + phase;
        const float TwoPi = Mathf.PI * 2f;

        Vector3 offset = Vector3.up * Mathf.Sin(t * bobSpeed * TwoPi) * bobHeight;
        transform.localPosition += offset - lastOffset;
        lastOffset = offset;

        float scale = 1f + Mathf.Sin(t * breatheSpeed * TwoPi) * breathe;
        transform.localScale = transform.localScale / lastScale * scale;
        lastScale = scale;

        float angle = Mathf.Sin(t * swingSpeed * TwoPi) * swingAngle;
        transform.localRotation *= Quaternion.Euler(0f, 0f, angle - lastAngle);
        lastAngle = angle;
    }
}
