using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

// Gắn vào nút bấm: nhấn xuống thì lún nhỏ lại, thả tay thì nảy lên rồi về kích thước cũ
// Dùng thời gian thực (unscaled) để vẫn chạy khi game đang Pause (timeScale = 0)
public class ButtonBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float pressedScale = 0.95f;  // Lún còn bao nhiêu khi đang nhấn
    [SerializeField] private float pressTime = 0.06f;
    [SerializeField] private float releaseTime = 0.2f;
    [SerializeField] private float overshoot = 1.2f;      // Độ nảy khi thả tay. 0 = không nảy, càng lớn càng nảy mạnh

    // Chỉ nhân thêm hệ số của riêng script này, để không đè lên script khác cũng đổi scale (vd IdleFloat)
    private float factor = 1f;
    private Coroutine routine;

    private void OnDisable()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        SetFactor(1f);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Play(pressedScale, pressTime, false);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Play(1f, releaseTime, true);
    }

    private void Play(float target, float duration, bool bounce)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ScaleTo(target, duration, bounce));
    }

    private IEnumerator ScaleTo(float target, float duration, bool bounce)
    {
        float start = factor;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = t / duration;
            k = bounce ? Ease.OutBack(k, overshoot) : Ease.OutQuad(k);
            SetFactor(Mathf.LerpUnclamped(start, target, k));
            yield return null;
        }
        SetFactor(target);
        routine = null;
    }

    private void SetFactor(float value)
    {
        transform.localScale = transform.localScale / factor * value;
        factor = value;
    }
}
