using DG.Tweening;
using UnityEngine;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng

// "Cảm giác" của 1 cửa mèo: chớp mắt khi rảnh, vui + thả tim khi ăn đúng block, lắc đầu + dấu X khi sai cửa.
// DoorInstance tự gắn script này. "cat" = object chứa thanh cửa + 2 mắt, nằm ở tâm cửa.
public class DoorFeel : MonoBehaviour
{
    private EffectsConfig cfg;
    private Transform cat;
    private Transform eyeA, eyeB;
    private Vector3 eyeScale;
    private SpriteRenderer bar;
    private float cell;
    private float nextBlink;
    private float lastWrong = -99f;

    public void Init(Transform catRoot, float cellWorld, SpriteRenderer barRenderer)
    {
        cfg = EffectsConfig.Current;
        cat = catRoot;
        cell = cellWorld;
        bar = barRenderer;
        eyeA = cat.Find("EyeA");
        eyeB = cat.Find("EyeB");
        if (eyeA != null) eyeScale = eyeA.localScale;
        nextBlink = Time.time + Random.Range(cfg.blinkWait.x, cfg.blinkWait.y);
    }

    private void Update()
    {
        if (cfg == null || Time.time < nextBlink) return;
        nextBlink = Time.time + Random.Range(cfg.blinkWait.x, cfg.blinkWait.y);
        Blink();
    }

    // Chớp mắt: mắt dẹt xuống rồi mở lại
    private void Blink()
    {
        foreach (Transform eye in new[] { eyeA, eyeB })
        {
            if (eye == null || !eye.gameObject.activeSelf) continue;
            eye.DOKill();
            eye.localScale = eyeScale;
            DOTween.Sequence().SetTarget(eye)
                .Append(eye.DOScaleY(eyeScale.y * 0.15f, 0.06f))
                .Append(eye.DOScaleY(eyeScale.y, 0.08f));
        }
    }

    // Ăn đúng block: cửa phồng sáng lên, mắt híp vui, 3 trái tim bay lên
    public void Happy(bool ateBlock = false)
    {
        ResetCat();
        cat.localScale = Vector3.one;
        cat.DOPunchScale(Vector3.one * 0.18f, cfg.doorGlowTime * 2.5f, 6, 0.6f);

        // Sáng lên: 1 vệt sáng trắng phủ dọc thanh cửa rồi tắt dần
        float length = Mathf.Max(bar.bounds.size.x, bar.bounds.size.y);
        SpriteRenderer glow = FxSprites.Spawn(FxSprites.Dot, cat.position, 1f, new Color(1f, 1f, 1f, 0.75f), bar.sortingOrder + 2);
        bool horizontal = bar.bounds.size.x >= bar.bounds.size.y;
        glow.transform.localScale = horizontal ? new Vector3(length, cell * 0.45f, 1f) : new Vector3(cell * 0.45f, length, 1f);
        DOTween.Sequence().SetTarget(glow)
            .Append(glow.DOFade(0f, cfg.doorGlowTime * 2f).SetEase(DOEase.InQuad))
            .OnComplete(() => Destroy(glow.gameObject));

        if (ateBlock)
        {
            Color doorColor = BlockArt.Base(GetComponent<DoorInstance>().ColorType);
            Color sparkleColor = Color.Lerp(doorColor, Color.white, 0.55f);
            float outwardAngle = bar.transform.eulerAngles.z + 90f;
            FxSprites.Burst(FxSprites.Star, cat.position, 4, cell * 0.23f, cell * 0.8f,
                sparkleColor, bar.sortingOrder + 20, spreadAngle: 100f, baseAngle: outwardAngle);
        }

        // Mắt híp lại (mèo cười) 0.6 giây
        foreach (Transform eye in new[] { eyeA, eyeB })
        {
            if (eye == null || !eye.gameObject.activeSelf) continue;
            eye.DOKill();
            DOTween.Sequence().SetTarget(eye)
                .Append(eye.DOScale(new Vector3(eyeScale.x * 1.3f, eyeScale.y * 0.35f, 1f), 0.08f))
                .AppendInterval(0.6f)
                .Append(eye.DOScale(eyeScale, 0.1f));
        }

        for (int i = 0; i < cfg.hearts; i++)
        {
            Vector3 start = cat.position + new Vector3(Random.Range(-0.3f, 0.3f) * cell, 0f, 0f);
            SpriteRenderer heart = FxSprites.Spawn(FxSprites.Heart, start, cell * 0.22f, new Color(1f, 0.45f, 0.6f), bar.sortingOrder + 20);
            Transform t = heart.transform;
            float delay = i * 0.08f;
            DOTween.Sequence().SetTarget(t)
                .AppendInterval(delay)
                .Append(t.DOMoveY(start.y + cell * 0.8f, 0.7f).SetEase(DOEase.OutQuad))
                .Join(t.DOMoveX(start.x + Random.Range(-0.25f, 0.25f) * cell, 0.7f))
                .Join(heart.DOFade(0f, 0.7f).SetEase(DOEase.InQuad))
                .OnComplete(() => Destroy(heart.gameObject));
        }
    }

    // Sai cửa: mèo lắc đầu ±8° hai lần, dấu X đỏ bật lên phía trên (bỏ rung màn hình vì kéo ngang qua cửa cũng bị rung, khó chịu)
    public void Wrong()
    {
        if (Time.time - lastWrong < 0.4f) return;   // Kéo qua lại liên tục thì không lắc dồn dập
        lastWrong = Time.time;
        ResetCat();
        cat.localRotation = Quaternion.identity;
        float a = cfg.wrongShakeAngle, t = cfg.wrongTime / 5f;
        DOTween.Sequence().SetTarget(cat)
            .Append(cat.DOLocalRotate(new Vector3(0, 0, a), t))
            .Append(cat.DOLocalRotate(new Vector3(0, 0, -a), t))
            .Append(cat.DOLocalRotate(new Vector3(0, 0, a), t))
            .Append(cat.DOLocalRotate(new Vector3(0, 0, -a), t))
            .Append(cat.DOLocalRotate(Vector3.zero, t));

        SpriteRenderer x = FxSprites.Spawn(FxSprites.Cross, cat.position + Vector3.up * cell * 0.45f, 0.01f, new Color(0.9f, 0.25f, 0.3f), bar.sortingOrder + 20);
        DOTween.Sequence().SetTarget(x.transform)
            .Append(x.transform.DOScale(cell * 0.32f, cfg.wrongTime * 0.5f).SetEase(DOEase.OutBack))
            .AppendInterval(0.25f)
            .Append(x.DOFade(0f, 0.2f))
            .OnComplete(() => Destroy(x.gameObject));

    }

    // Dừng hiệu ứng đang chạy dở và đưa mèo cửa về tư thế chuẩn
    private void ResetCat()
    {
        cat.DOKill();
        cat.localRotation = Quaternion.identity;
        cat.localScale = Vector3.one;
    }

    private void OnDestroy()
    {
        if (cat != null) cat.DOKill();
        if (eyeA != null) eyeA.DOKill();
        if (eyeB != null) eyeB.DOKill();
        if (bar != null) bar.DOKill();
    }
}
