using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng

// Gắn vào panel popup (Win, Lose, Pause, Profile, Settings...): mỗi lần bật lên thì
//   - nền tối hiện dần, thẻ và nút giữ nguyên màu
//   - từng object con (thẻ popup, nút...) bật từ nhỏ ra to, vượt quá 1 chút rồi nảy về (OutBack), lần lượt cách nhau stagger
//   - thẻ hơi lắc nhẹ khi đáp cho "dẻo"
// Dismiss(): thu nhỏ + mờ đi rồi tắt panel. Chạy bằng giờ thật (unscaled) nên vẫn mượt khi game đang Pause.
// Object con kéo giãn toàn màn hình (vd nền tối "Dim") thì chỉ mờ dần, không phóng to.
[RequireComponent(typeof(CanvasGroup), typeof(RectTransform))]
public class PopupPop : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float fadeTime = 0.15f;
    [SerializeField, Min(0.01f)] private float popTime = 0.4f;
    [SerializeField] private float startScale = 0.6f;
    [SerializeField] private float stagger = 0.05f;
    [SerializeField] private float overshoot = 2.2f;     // Càng lớn càng nảy
    [SerializeField] private bool shake;                 // Bật cho popup thua: lắc ngang sau khi bật ra

    private readonly List<(RectTransform rect, Vector3 scale, Vector2 pos, Quaternion rot)> content =
        new List<(RectTransform, Vector3, Vector2, Quaternion)>();
    private CanvasGroup group;
    private readonly List<(Graphic graphic, Color color)> backdrops = new();
    private readonly List<(Selectable button, ColorBlock colors)> buttonColors = new();
    private Sequence anim;
    private bool closing;

    private void Awake() => group = GetComponent<CanvasGroup>();

    private void OnEnable()
    {
        closing = false;
        content.Clear();
        backdrops.Clear();
        if (IsFullScreen((RectTransform)transform)) AddBackdrop(transform);
        foreach (Transform child in transform)
        {
            if (!(child is RectTransform rect) || !child.gameObject.activeSelf) continue;
            if (IsFullScreen(rect))
            {
                AddBackdrop(rect);
                continue;
            }
            content.Add((rect, rect.localScale, rect.anchoredPosition, rect.localRotation));
        }

        anim?.Kill();
        group.alpha = 1f;
        LockInteraction();
        anim = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        foreach (var (graphic, color) in backdrops)
        {
            graphic.color = new Color(color.r, color.g, color.b, 0f);
            anim.Insert(0f, graphic.DOFade(color.a, fadeTime));
        }
        for (int i = 0; i < content.Count; i++)
        {
            var c = content[i];
            c.rect.localScale = c.scale * startScale;
            float delay = stagger * i;
            anim.Insert(delay, c.rect.DOScale(c.scale, popTime).SetEase(DOEase.OutBack, overshoot + 0.9f));
            // Lắc nhẹ khi đáp (chỉ thẻ đầu tiên, thường là khung popup)
            if (i == 0) anim.Insert(delay + popTime * 0.35f, c.rect.DOPunchRotation(new Vector3(0f, 0f, 4f), popTime, 6, 0.6f));
        }
        if (shake && content.Count > 0)
        {
            foreach (var c in content)
                anim.Insert(popTime + stagger * content.Count, c.rect.DOShakeAnchorPos(0.3f, new Vector2(14f, 0f), 18, 0f));
        }
        anim.OnComplete(() =>
        {
            UnlockInteraction();
            Restore();
        });
    }

    private void OnDisable()
    {
        anim?.Kill();
        anim = null;
        Restore();
        group.alpha = 1f;
        UnlockInteraction();
        closing = false;
    }

    // Đóng popup: thẻ thu nhỏ hơi lún (InBack) + mờ đi, xong thì tắt panel rồi gọi onClosed
    public void Dismiss(Action onClosed = null)
    {
        if (closing || !isActiveAndEnabled) return;
        closing = true;
        anim?.Kill();
        Restore();
        LockInteraction();
        anim = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        foreach (var c in content) anim.Join(c.rect.DOScale(c.scale * 0.8f, fadeTime + 0.05f).SetEase(DOEase.InBack));
        anim.Join(group.DOFade(0f, fadeTime + 0.05f));
        anim.OnComplete(() =>
        {
            anim = null;
            gameObject.SetActive(false);   // OnDisable trả mọi thứ về như cũ
            onClosed?.Invoke();
        });
    }

    private void Restore()
    {
        foreach (var (graphic, color) in backdrops)
        {
            if (graphic != null) graphic.color = color;
        }
        foreach (var c in content)
        {
            if (c.rect == null) continue;
            c.rect.localScale = c.scale;
            c.rect.anchoredPosition = c.pos;
            c.rect.localRotation = c.rot;
        }
    }

    private void AddBackdrop(Transform target)
    {
        if (target.TryGetComponent(out Graphic graphic))
            backdrops.Add((graphic, graphic.color));
    }

    private void LockInteraction()
    {
        if (!group.interactable) return;
        foreach (Selectable button in GetComponentsInChildren<Selectable>(true))
        {
            if (!button.IsInteractable() || button.transition != Selectable.Transition.ColorTint) continue;
            ColorBlock original = button.colors;
            buttonColors.Add((button, original));
            ColorBlock duringMotion = original;
            duringMotion.disabledColor = original.normalColor;
            button.colors = duringMotion;
        }
        group.interactable = false;
    }

    private void UnlockInteraction()
    {
        group.interactable = true;
        foreach (var (button, colors) in buttonColors)
        {
            if (button != null) button.colors = colors;
        }
        buttonColors.Clear();
    }

    private static bool IsFullScreen(RectTransform rect) => rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one;
}
