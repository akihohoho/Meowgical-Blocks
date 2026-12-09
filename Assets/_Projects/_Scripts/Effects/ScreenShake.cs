using DG.Tweening;
using UnityEngine;

// Rung camera một chút (sai cửa...). DOShakePosition tự trả camera về chỗ cũ khi xong.
public static class ScreenShake
{
    public static void Play(float strength, float time)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        cam.transform.DOComplete();   // Đang rung dở thì cho về chỗ cũ trước
        cam.transform.DOShakePosition(time, new Vector3(strength, strength, 0f), 25, 90f, false, true);
    }
}
