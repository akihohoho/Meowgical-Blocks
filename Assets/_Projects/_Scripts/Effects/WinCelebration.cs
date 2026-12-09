using System;
using DG.Tweening;
using UnityEngine;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng

// Chuỗi ăn mừng khi thắng, chạy TRƯỚC khi popup Win hiện:
//   1. Mọi con mèo cửa vui (nảy + tim)
//   2. Pháo giấy rơi từ mép trên màn hình xuống
//   3. Chờ một nhịp rồi gọi showPanel (popup Win bật ra, PopupPop lo phần nảy từng nút)
public static class WinCelebration
{
    private const string Id = "WinCelebration";   // Để huỷ được nếu người chơi rời màn giữa chừng

    private static readonly Color[] Confetti =
    {
        new Color32(0xFF, 0xD5, 0x4F, 0xFF),   // Vàng
        new Color32(0xFF, 0x7F, 0x9C, 0xFF),   // Hồng
        new Color32(0x5B, 0xBD, 0xFF, 0xFF),   // Xanh dương
        new Color32(0x5A, 0xD3, 0x94, 0xFF),   // Xanh lá
        new Color32(0xAE, 0x8B, 0xFF, 0xFF),   // Tím
    };

    public static void Play(Action showPanel, float panelDelay = 0.8f)
    {
        Stop();

        // 1. Mèo vui
        foreach (DoorFeel door in UnityEngine.Object.FindObjectsByType<DoorFeel>(FindObjectsSortMode.None))
            door.Happy();

        // 2. Pháo giấy
        Camera cam = Camera.main;
        if (cam != null) SpawnConfetti(cam, 40);

        // 3. Hiện popup
        DOVirtual.DelayedCall(panelDelay, () => showPanel?.Invoke()).SetId(Id);
    }

    // Rời màn trước khi popup kịp hiện: huỷ lời gọi đang chờ
    public static void Stop() => DOTween.Kill(Id);

    private static void SpawnConfetti(Camera cam, int count)
    {
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        Vector3 c = cam.transform.position;
        float size = halfW * 0.06f;

        for (int i = 0; i < count; i++)
        {
            // Mỗi mảnh: bắt đầu trên mép màn hình, rơi xuống dưới mép, vừa rơi vừa lắc ngang + xoay
            Vector3 from = new Vector3(c.x + UnityEngine.Random.Range(-halfW, halfW), c.y + halfH + size, 0f);
            Vector3 to = new Vector3(from.x + UnityEngine.Random.Range(-halfW, halfW) * 0.3f, c.y - halfH - size, 0f);
            Sprite sprite = UnityEngine.Random.value < 0.5f ? FxSprites.Star : FxSprites.Dot;
            Color color = Confetti[UnityEngine.Random.Range(0, Confetti.Length)];

            SpriteRenderer sr = FxSprites.Spawn(sprite, from, size * UnityEngine.Random.Range(0.6f, 1.2f), color, 500);
            Transform t = sr.transform;
            float time = UnityEngine.Random.Range(1.4f, 2.2f);
            float delay = UnityEngine.Random.Range(0f, 0.5f);

            DOTween.Sequence()
                .AppendInterval(delay)
                .Append(t.DOMove(to, time).SetEase(DOEase.InQuad))
                .Join(t.DORotate(new Vector3(0f, 0f, UnityEngine.Random.Range(-540f, 540f)), time, RotateMode.FastBeyond360))
                .Join(t.DOScaleX(t.localScale.x * 0.3f, 0.25f).SetLoops(Mathf.RoundToInt(time / 0.25f), LoopType.Yoyo))   // Lật như giấy
                .OnComplete(() => UnityEngine.Object.Destroy(sr.gameObject));
        }
    }
}
