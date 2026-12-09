using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng

// Hiệu ứng cho chữ đồng hồ trên HUD. GameUI tự gắn vào timerText.
//  - Sắp hết giờ: mỗi lần sang giây mới thì số phình 1.2 rồi về 1, chữ đổi màu cảnh báo
//  - Bị đóng băng (booster Hourglass): chữ xanh băng, phập phồng chậm,
//    bên dưới có nhãn "Frozen 10s" đếm ngược; hết băng thì nảy 1 cái rồi về bình thường
public class TimerFeel : MonoBehaviour
{
    private TMP_Text text;
    private Color normalColor;
    private static readonly Color WarningColor = new Color32(255, 176, 194, 255);
    private Image pill;
    private Sprite normalPill, warningPill;
    private readonly Image[] rings = new Image[2];
    private Sequence ringPulse;
    private Vector3 baseScale;
    private int lastSecond = -1;
    private bool warning;

    private bool frozen;
    private CanvasGroup frozenBadge;
    private TMP_Text frozenLabel;
    private int lastFrozenSecond = -1;

    public void Init(TMP_Text timerText)
    {
        text = timerText;
        normalColor = text.color;
        baseScale = text.transform.localScale;
        pill = text.transform.parent.Find("timer_pill")?.GetComponent<Image>();
        if (pill == null) return;
        normalPill = pill.sprite;
        warningPill = Resources.Load<Sprite>("UI/TimerDanger");
        Sprite ring = Resources.Load<Sprite>("UI/TimerPulse");
        if (ring == null) return;
        for (int i = 0; i < rings.Length; i++)
        {
            Image image = new GameObject("Timer Pulse", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.gameObject.layer = pill.gameObject.layer;
            RectTransform rect = image.rectTransform;
            rect.SetParent(pill.rectTransform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            image.sprite = ring;
            image.preserveAspect = pill.preserveAspect;
            image.raycastTarget = false;
            image.color = Color.clear;
            rings[i] = image;
        }
    }

    // GameUI gọi mỗi khi thời gian thay đổi
    public void Show(int seconds, bool isWarning)
    {
        EffectsConfig cfg = EffectsConfig.Current;
        bool entering = isWarning && !warning;
        bool changed = isWarning != warning;
        warning = isWarning;
        if (frozen) return;   // Đang băng: giữ màu băng, không đập

        text.color = warning ? WarningColor : normalColor;
        if (changed) SetWarningArt(warning);
        if (entering) PulseRings();

        // Sang giây mới trong lúc cảnh báo: đập 1 nhịp
        if (warning && seconds != lastSecond)
        {
            PulseDigits(cfg.timerPunch, entering || seconds <= 3);
        }
        lastSecond = seconds;
    }

    // GameManager.OnFreezeChanged: số giây băng còn lại (0 = hết băng)
    public void Frozen(float left)
    {
        EffectsConfig cfg = EffectsConfig.Current;

        if (left > 0f && !frozen) StartFrozen(cfg);
        else if (left <= 0f && frozen) StopFrozen();

        if (!frozen) return;

        // Cập nhật nhãn đếm ngược, mỗi giây mới thì nhãn nảy nhẹ
        int sec = Mathf.CeilToInt(left);
        if (sec != lastFrozenSecond)
        {
            lastFrozenSecond = sec;
            frozenLabel.text = "Frozen " + sec + "s";
        }
    }

    private void StartFrozen(EffectsConfig cfg)
    {
        frozen = true;
        lastFrozenSecond = -1;
        text.color = cfg.frozenColor;
        SetWarningArt(false);

        // Đồng hồ nảy mạnh 1 cái rồi phập phồng chậm suốt lúc băng
        Transform t = text.transform;
        t.DOKill();
        t.localScale = baseScale * 1.3f;
        t.DOScale(baseScale, 0.3f).SetEase(DOEase.OutBack)
            .OnComplete(() => t.DOScale(baseScale * cfg.frozenPulse, 0.6f)
                .SetEase(DOEase.InOutSine).SetLoops(-1, LoopType.Yoyo));

        if (frozenBadge == null) BuildFrozenBadge();
        frozenLabel.color = cfg.frozenColor;
        frozenBadge.DOKill();
        frozenBadge.gameObject.SetActive(true);
        frozenBadge.alpha = 0f;
        frozenBadge.DOFade(1f, 0.16f);
    }

    private void BuildFrozenBadge()
    {
        var pill = text.transform.parent.Find("timer_pill") as RectTransform;
        var badge = new GameObject("Frozen Badge", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        badge.layer = text.gameObject.layer;
        var rect = (RectTransform)badge.transform;
        rect.SetParent(pill != null ? pill : text.rectTransform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = Vector2.down * 12f;
        rect.sizeDelta = new Vector2(250f, 52f);

        Image background = badge.GetComponent<Image>();
        background.sprite = Toast.RoundSprite;
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 2f;
        background.color = new Color32(46, 31, 82, 255);
        background.raycastTarget = false;
        frozenBadge = badge.GetComponent<CanvasGroup>();
        frozenBadge.blocksRaycasts = false;

        var label = new GameObject("Frozen Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.layer = badge.layer;
        var labelRect = (RectTransform)label.transform;
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(10f, 0f);
        labelRect.offsetMax = new Vector2(-10f, 0f);
        frozenLabel = label.GetComponent<TMP_Text>();
        frozenLabel.font = text.font;
        frozenLabel.fontSharedMaterial = text.fontSharedMaterial;
        frozenLabel.fontSize = 36f;
        frozenLabel.enableAutoSizing = true;
        frozenLabel.fontSizeMin = 26f;
        frozenLabel.fontSizeMax = 36f;
        frozenLabel.textWrappingMode = TextWrappingModes.NoWrap;
        frozenLabel.alignment = TextAlignmentOptions.Center;
        frozenLabel.raycastTarget = false;
    }

    private void StopFrozen()
    {
        frozen = false;
        text.color = warning ? WarningColor : normalColor;
        SetWarningArt(warning);
        Punch(1.2f, 0.3f);   // Băng tan: đồng hồ nảy 1 cái rồi chạy tiếp

        if (frozenBadge != null)
        {
            frozenBadge.DOKill();
            frozenBadge.DOFade(0f, 0.18f).OnComplete(() => frozenBadge.gameObject.SetActive(false));
        }
    }

    private void OnDisable()
    {
        if (text == null) return;
        text.transform.DOKill();
        text.transform.localScale = baseScale;
        text.color = normalColor;
        SetWarningArt(false);
        frozen = warning = false;
        lastSecond = -1;
        if (frozenBadge == null) return;
        frozenBadge.DOKill();
        frozenBadge.gameObject.SetActive(false);
    }

    private void SetWarningArt(bool enabled)
    {
        if (pill != null && warningPill != null) pill.sprite = enabled ? warningPill : normalPill;
        if (enabled) return;
        ringPulse?.Kill();
        foreach (Image ring in rings)
        {
            if (ring != null) ring.color = Color.clear;
        }
    }

    private void PulseRings()
    {
        ringPulse?.Kill();
        ringPulse = DOTween.Sequence();
        for (int i = 0; i < rings.Length; i++)
        {
            Image ring = rings[i];
            if (ring == null) continue;
            float delay = 0.09f * i;
            float opacity = i == 0 ? 0.95f : 0.68f;
            ring.color = Color.clear;
            ring.rectTransform.localScale = Vector3.one;
            ringPulse.Insert(delay, ring.DOFade(opacity, 0.055f));
            ringPulse.Insert(delay + 0.055f, ring.DOFade(0f, 0.48f).SetEase(DOEase.InQuad));
            ringPulse.Insert(delay, ring.rectTransform.DOScale(new Vector3(1.25f + i * 0.09f, 1.4f + i * 0.15f, 1f), 0.54f)
                .SetEase(DOEase.OutCubic));
        }
    }

    private void PulseDigits(float scale, bool strongBeat)
    {
        Transform t = text.transform;
        t.DOKill();
        t.localScale = baseScale;
        float peak = Mathf.Max(1.23f, scale) + (strongBeat ? 0.09f : 0f);
        DOTween.Sequence().SetTarget(t)
            .Append(t.DOScale(baseScale * peak, 0.075f).SetEase(DOEase.OutQuad))
            .Append(t.DOScale(baseScale * 0.97f, 0.13f).SetEase(DOEase.InOutSine))
            .Append(t.DOScale(baseScale, 0.09f).SetEase(DOEase.OutQuad));
    }

    private void Punch(float scale, float time)
    {
        Transform t = text.transform;
        t.DOKill();
        t.localScale = baseScale * scale;
        t.DOScale(baseScale, time).SetEase(DOEase.OutQuad);
    }
}
