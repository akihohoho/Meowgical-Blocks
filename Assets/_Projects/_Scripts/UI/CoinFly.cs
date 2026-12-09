using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using DOEase = DG.Tweening.Ease;   // Tên "Ease" đã trùng với class Ease của project

// Hiệu ứng nhận xu: nhiều đồng xu bung ra từ 1 điểm rồi lần lượt bay vào ô xu.
// Mỗi đồng bay tới nơi thì cộng phần xu của nó vào ví => số trên ô xu tăng dần theo.
// Cách dùng: CoinFly.Play(nútNhận, 40, () => { ...làm tiếp... });
public static class CoinFly
{
    private const int MaxCoins = 10;        // Nhiều nhất bao nhiêu đồng bay
    private const float CoinSize = 90f;     // Cỡ đồng xu (px trên Canvas 1080x1920)

    public static void Play(RectTransform from, int amount, Action onDone)
    {
        RectTransform canvas = Toast.Canvas;
        CounterDisplay target = CounterDisplay.ActiveCoinCounter;
        Sprite sprite = Resources.Load<Sprite>("UI/Coin");

        // Thiếu thứ gì thì cộng xu luôn, bỏ qua hiệu ứng
        if (amount <= 0 || canvas == null || target == null || sprite == null || from == null)
        {
            Wallet.Add(amount);
            onDone?.Invoke();
            return;
        }

        int count = Mathf.Clamp(amount / 5, 3, MaxCoins);
        int arrived = 0;   // Số đồng đã bay tới

        for (int i = 0; i < count; i++)
        {
            // Chia đều số xu cho các đồng, đồng cuối lấy phần còn lại
            int share = (i == count - 1) ? amount - (amount / count) * (count - 1) : amount / count;

            RectTransform coin = NewCoin(canvas, sprite);
            coin.position = from.position;

            // Bung ra 1 điểm ngẫu nhiên quanh nút, chờ chút, rồi bay vào ô xu
            Vector3 burst = from.position + (Vector3)(UnityEngine.Random.insideUnitCircle * 220f * canvas.lossyScale.x);
            float delay = i * 0.06f;

            DOTween.Sequence().SetUpdate(true)
                .Append(coin.DOMove(burst, 0.3f).SetEase(DOEase.OutCubic))
                .Join(coin.DOScale(1f, 0.3f).From(0.3f).SetEase(DOEase.OutBack))
                .AppendInterval(0.15f + delay)
                .Append(coin.DOMove(target.transform.position, 0.5f).SetEase(DOEase.InCubic))
                .Join(coin.DOScale(0.6f, 0.5f))
                .OnComplete(() =>
                {
                    UnityEngine.Object.Destroy(coin.gameObject);
                    Wallet.Add(share);
                    target.Punch();
                    Sfx.Play(SfxType.CoinArrive);

                    arrived++;
                    if (arrived == count) onDone?.Invoke();
                });
        }
    }

    private static RectTransform NewCoin(RectTransform canvas, Sprite sprite)
    {
        var go = new GameObject("FlyingCoin", typeof(RectTransform), typeof(Image));
        go.layer = canvas.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(canvas, false);
        rect.SetAsLastSibling();               // Vẽ trên cùng (trên cả popup Win)
        rect.sizeDelta = Vector2.one * CoinSize;
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;           // Không chặn bấm
        return rect;
    }
}
