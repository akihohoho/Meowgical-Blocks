using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Chế độ "chọn mục tiêu" của booster Magnet / Wand:
//   cả bàn chơi tối lại (1 tấm đen mờ phủ màn hình), chỉ các khối/cửa dùng được là sáng và phập phồng.
// Cách làm: tấm tối có thứ tự vẽ Dim; mục tiêu được đẩy thứ tự vẽ lên + Boost (cao hơn tấm tối).
public static class BoosterTargeting
{
    private const int Dim = 900;      // Thứ tự vẽ tấm tối
    private const int Boost = 1000;   // Mục tiêu được cộng thêm chừng này (nổi trên tấm tối)

    private static SpriteRenderer dim;
    private static GameObject tapShield;
    private static readonly List<BlockInstance> blocks = new List<BlockInstance>();
    private static readonly List<(Renderer r, int order)> doorParts = new List<(Renderer, int)>();
    private static readonly List<(Transform t, Vector3 scale)> doorRoots = new List<(Transform, Vector3)>();

    public static bool Active => dim != null;

    public static void Begin(List<BlockInstance> targetBlocks, List<DoorInstance> targetDoors)
    {
        End();
        Camera cam = Camera.main;
        if (cam == null) return;

        // Tấm tối phủ kín màn hình (to gấp đôi cho chắc)
        dim = FxSprites.Spawn(MechanicVisual.Square, cam.transform.position + Vector3.forward * 5f, 1f, new Color(0.05f, 0.02f, 0.12f, 0f), Dim);
        dim.name = "BoosterDim";
        float h = cam.orthographicSize * 4f;
        dim.transform.localScale = new Vector3(h * cam.aspect, h, 1f);
        dim.DOFade(0.65f, 0.2f);
        RectTransform canvas = Toast.Canvas;
        if (canvas != null)
        {
            tapShield = new GameObject("Booster Target Input", typeof(RectTransform), typeof(Image));
            tapShield.layer = canvas.gameObject.layer;
            RectTransform rect = (RectTransform)tapShield.transform;
            rect.SetParent(canvas, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            tapShield.GetComponent<Image>().color = Color.clear;
        }

        foreach (BlockInstance b in targetBlocks)
        {
            if (b == null) continue;
            b.SetHighlight(true, Boost);
            blocks.Add(b);
        }
        foreach (DoorInstance d in targetDoors)
        {
            if (d == null) continue;
            foreach (Renderer r in d.GetComponentsInChildren<Renderer>())
            {
                doorParts.Add((r, r.sortingOrder));
                r.sortingOrder += Boost;
            }
            doorRoots.Add((d.transform, d.transform.localScale));
            d.transform.DOScale(d.transform.localScale * 1.06f, 0.4f).SetLoops(-1, LoopType.Yoyo).SetEase(DG.Tweening.Ease.InOutSine);
        }
    }

    public static void End()
    {
        // Keep blocking the current UI press until Unity finishes processing the frame.
        if (tapShield != null) Object.Destroy(tapShield);
        tapShield = null;
        if (dim != null)
        {
            SpriteRenderer old = dim;
            old.DOKill();
            old.DOFade(0f, 0.15f).OnComplete(() => { if (old != null) Object.Destroy(old.gameObject); });
            dim = null;
        }
        foreach (BlockInstance b in blocks)
        {
            if (b != null) b.SetHighlight(false, 0);
        }
        blocks.Clear();
        foreach (var (r, order) in doorParts)
        {
            if (r == null) continue;
            r.sortingOrder = order;
        }
        doorParts.Clear();
        foreach (var (t, scale) in doorRoots)
        {
            if (t == null) continue;
            t.DOKill();
            t.localScale = scale;
        }
        doorRoots.Clear();
    }
}
