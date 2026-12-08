using UnityEngine;

// Các hàm "easing" dùng chung cho hiệu ứng UI. t chạy từ 0 đến 1
public static class Ease
{
    // Chậm dần về cuối
    public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);

    // Vượt quá đích một chút rồi bật về (cảm giác "nảy")
    public static float OutBack(float t, float overshoot = 1.70158f)
    {
        t -= 1f;
        return 1f + t * t * ((overshoot + 1f) * t + overshoot);
    }
}
