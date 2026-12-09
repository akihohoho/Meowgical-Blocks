using DG.Tweening;
using UnityEngine;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng

// Mở màn level: bàn phóng từ 0.9 lên 1 và hiện dần -> các block rơi xuống lần lượt (cách nhau 0.03s) -> cửa bật ra sau cùng.
// LevelManager gọi Play() ngay sau khi sinh xong bàn, block, cửa.
public static class LevelIntro
{
    public static void Play(Transform board, Transform blocks, Transform doors)
    {
        // 1. Bàn
        board.DOKill();
        board.localScale = Vector3.one * 0.9f;
        board.DOScale(1f, 0.3f).SetEase(DOEase.OutBack);
        foreach (SpriteRenderer sr in board.GetComponentsInChildren<SpriteRenderer>())
        {
            Color c = sr.color;
            sr.color = new Color(c.r, c.g, c.b, 0f);
            sr.DOFade(c.a, 0.25f);
        }

        // 2. Block rơi lần lượt
        float delay = 0.15f;
        foreach (Transform child in blocks)
        {
            BlockFeel feel = child.GetComponent<BlockFeel>();
            if (feel == null) continue;
            feel.DropIn(delay);
            delay += 0.03f;
        }

        // 3. Cửa bật ra sau cùng
        delay += 0.25f;
        foreach (Transform door in doors)
        {
            Transform cat = door.Find("Cat");
            if (cat == null) continue;
            cat.DOKill();
            cat.localScale = Vector3.zero;
            cat.DOScale(1f, 0.25f).SetDelay(delay).SetEase(DOEase.OutBack);
            delay += 0.04f;
        }
    }
}
