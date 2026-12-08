using System.Collections;
using UnityEngine;

// Gắn vào panel popup (Win, Lose, Pause): mỗi lần panel bật lên thì nền mờ dần hiện ra,
// còn nội dung bên trong (các object con) bật to ra có độ nảy, lần lượt từng cái
[RequireComponent(typeof(CanvasGroup))]
public class PopupPop : MonoBehaviour
{
    [SerializeField] private float fadeTime = 0.15f;
    [SerializeField] private float popTime = 0.35f;
    [SerializeField] private float startScale = 0.6f;
    [SerializeField] private float stagger = 0.06f;     // Con sau bật ra trễ hơn con trước bao nhiêu giây
    [SerializeField] private bool shake = false;        // Bật cho LosePanel: rung nhẹ sau khi bật ra

    private CanvasGroup group;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        StartCoroutine(Show());
    }

    private IEnumerator Show()
    {
        group.alpha = 0f;
        foreach (Transform child in transform) child.localScale = Vector3.one * startScale;

        // Mỗi con có thời điểm bắt đầu riêng (stagger), chạy chung trong một vòng lặp
        int count = transform.childCount;
        float total = Mathf.Max(fadeTime, popTime + stagger * (count - 1));
        for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Clamp01(t / fadeTime);
            for (int i = 0; i < count; i++)
            {
                float k = Mathf.Clamp01((t - stagger * i) / popTime);
                transform.GetChild(i).localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, Ease.OutBack(k));
            }
            yield return null;
        }
        group.alpha = 1f;
        foreach (Transform child in transform) child.localScale = Vector3.one;

        if (shake) yield return Shake();
    }

    // Rung các object con (không rung nền mờ phía sau, để mép màn hình không bị lộ)
    private IEnumerator Shake()
    {
        const float duration = 0.3f, strength = 12f;
        Vector3 last = Vector3.zero;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float damping = 1f - t / duration;
            Vector3 offset = Vector3.right * Mathf.Sin(t * 60f) * strength * damping;
            foreach (Transform child in transform) child.localPosition += offset - last;
            last = offset;
            yield return null;
        }
        foreach (Transform child in transform) child.localPosition -= last;
    }
}
