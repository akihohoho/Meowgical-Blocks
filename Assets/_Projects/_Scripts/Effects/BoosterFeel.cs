using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng

// Hiệu ứng cho booster. Toàn hàm tĩnh, BoosterManager gọi.
//  - Nút: bấm thì nảy, số lượt giảm thì số nảy, còn khoá thì lắc
//  - Hourglass: icon lật ngược
//  - Wand: sao xoáy vào mục tiêu rồi "bụp"
//  - Magnet: vệt gió bám đuôi khối đang bay vào cửa
public static class BoosterFeel
{
    private static readonly Color Gold = new Color(1f, 0.88f, 0.45f);
    private static readonly Color Wind = new Color(1f, 1f, 1f, 0.7f);

    // Nút booster bị bấm: phình lên rồi nảy về
    public static void ButtonPress(Transform button)
    {
        if (button == null || button.GetComponent<ButtonBounce>() != null) return;   // ButtonBounce đã lo phần nảy
        button.DOKill(true);   // true = tua hiệu ứng cũ tới cuối để scale về đúng gốc
        button.DOPunchScale(Vector3.one * EffectsConfig.Current.buttonPunch, 0.25f, 6, 0.5f);
    }

    // Số lượt thay đổi: số phình 1.4 rồi về
    public static void CountBounce(TMP_Text count)
    {
        if (count == null) return;
        Transform t = count.transform;
        t.DOKill(true);
        t.DOPunchScale(Vector3.one * 0.4f, 0.3f, 5, 0.5f);
    }

    // Bấm booster còn khoá / hết lượt: lắc ngang
    public static void Deny(Transform button)
    {
        Sfx.Play(SfxType.BoosterDeny);
        if (button == null) return;
        button.DOKill(true);
        button.DOShakeRotation(0.3f, new Vector3(0f, 0f, 12f), 20, 0f);
    }

    // Hourglass: icon lật ngược 180 độ rồi lật lại về 0 (đồng hồ cát được dốc ngược)
    public static void HourglassFlip(Transform icon)
    {
        Sfx.Play(SfxType.BoosterHourglass);
        if (icon == null) return;
        icon.DOKill(true);
        icon.localRotation = Quaternion.identity;
        DOTween.Sequence().SetTarget(icon)
            .Append(icon.DOLocalRotate(new Vector3(0f, 0f, 180f), 0.3f).SetEase(DOEase.OutBack))
            .AppendInterval(0.15f)
            .Append(icon.DOLocalRotate(Vector3.zero, 0.2f));
    }

    // Wand: vài ngôi sao xếp vòng tròn quanh mục tiêu, vừa xoay vừa thu vào giữa. Tới nơi thì gọi onArrive
    public static void WandSpiral(Vector3 center, float cell, int sorting, Action onArrive)
    {
        Sfx.Play(SfxType.BoosterWand, center);
        EffectsConfig cfg = EffectsConfig.Current;
        int count = cfg.wandStars;
        float radius = cell * 1.4f;

        for (int i = 0; i < count; i++)
        {
            float startAngle = 360f * i / count;
            SpriteRenderer sr = FxSprites.Spawn(FxSprites.Star, center, cell * 0.2f, Gold, sorting);
            Transform t = sr.transform;

            // k chạy 0 -> 1: góc quay thêm 1 vòng, bán kính co từ radius về 0
            DOTween.To(() => 0f, k =>
                {
                    float a = (startAngle + 360f * k) * Mathf.Deg2Rad;
                    float r = radius * (1f - k);
                    t.position = center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
                    t.localScale = Vector3.one * cell * 0.2f * (1f - 0.5f * k);
                }, 1f, cfg.wandSpiralTime)
                .SetEase(DOEase.InQuad)
                .OnComplete(() => UnityEngine.Object.Destroy(sr.gameObject));
        }

        DOVirtual.DelayedCall(cfg.wandSpiralTime, () => onArrive?.Invoke());
    }

    // Magnet: 1 chuỗi chấm sáng chạy từ cửa về khối (lực hút), rồi nam châm nhỏ loé ở cửa
    public static void MagnetBeam(Vector3 from, Vector3 to, float cell, int sorting)
    {
        Sfx.Play(SfxType.BoosterMagnet, from);
        for (int i = 0; i < 8; i++)
        {
            float delay = i * 0.03f;
            SpriteRenderer sr = FxSprites.Spawn(FxSprites.Dot, to, cell * 0.16f, new Color(1f, 0.55f, 0.65f, 0f), sorting);
            Transform t = sr.transform;
            DOTween.Sequence()
                .AppendInterval(delay)
                .Append(sr.DOFade(0.9f, 0.05f))
                .Append(t.DOMove(from, 0.25f).SetEase(DOEase.InQuad))
                .Join(t.DOScale(cell * 0.06f, 0.25f))
                .OnComplete(() => UnityEngine.Object.Destroy(sr.gameObject));
        }
        FxSprites.Burst(FxSprites.Star, to, 5, cell * 0.16f, cell * 0.5f, Gold, sorting, 0.35f);
    }

    // Magnet: trong lúc khối bay, cứ 0.04s thả 1 chấm trắng ở đuôi khối, chấm mờ dần
    public static void MagnetTrail(Transform block, float cell, int sorting)
    {
        if (block == null) return;
        int dots = Mathf.Max(1, Mathf.RoundToInt(EffectsConfig.Current.magnetTrailTime / 0.04f));
        DOTween.Sequence()
            .AppendInterval(0.04f)
            .AppendCallback(() =>
            {
                if (block == null) return;   // Khối đã bị huỷ
                SpriteRenderer sr = FxSprites.Spawn(FxSprites.Dot, block.position, cell * 0.25f, Wind, sorting);
                DOTween.Sequence()
                    .Join(sr.transform.DOScale(0f, 0.3f))
                    .Join(sr.DOFade(0f, 0.3f))
                    .OnComplete(() => UnityEngine.Object.Destroy(sr.gameObject));
            })
            .SetLoops(dots);
    }
}
