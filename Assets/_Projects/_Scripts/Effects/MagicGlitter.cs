using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng

// Khối phép / cửa phép lấp lánh như kim tuyến:
//  1. Lớp ánh cầu vồng (óng ánh) phủ lên khối, đổi màu chậm + sáng/tối nhẹ
//  2. Sao 4 cánh nhỏ liên tục loé lên ở chỗ ngẫu nhiên trên khối (bung ra, xoay, tắt)
//  3. Ngôi sao huy hiệu có quầng sáng vàng phía sau, thở nhịp nhàng
// BlockMechanic gắn script này cho khối phép; DoorMechanic gắn cho cửa phép (InitDoor).
public class MagicGlitter : MonoBehaviour
{
    private static readonly Color[] GlitterColors =
    {
        Color.white,
        new Color(1f, 0.93f, 0.55f),   // Vàng kim
        new Color(1f, 0.75f, 0.95f),   // Hồng
        new Color(0.7f, 0.95f, 1f),    // Xanh băng
    };

    private readonly List<Vector3> spots = new List<Vector3>();   // Các điểm (local) có thể loé sao
    private float cell;
    private int order;
    private float nextTwinkle;
    private SpriteRenderer shimmer;     // Lớp ánh cầu vồng (null với cửa)
    private Transform halo;
    private Renderer baseRenderer;      // Hình khối: lấy thứ tự vẽ hiện tại (khối đang nhấc được đẩy lên trên)

    // Khối phép
    public void Init(BlockInstance block, int sortingOrder)
    {
        cell = block.CellSize * block.CellDistance.x;
        order = sortingOrder;
        baseRenderer = MechanicVisual.FindBlockMesh(block);
        float pitchY = block.CellSize * block.CellDistance.y;
        foreach (Vector2Int c in block.Shape) spots.Add(new Vector3(c.x * cell, c.y * pitchY, 0f));

        // Lớp óng ánh: cùng hình khối, màu trắng, tô màu cầu vồng trong Update
        var go = new GameObject("Mech_Shimmer");
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);
        go.transform.localScale = new Vector3(1f, pitchY / cell, 1f);
        shimmer = go.AddComponent<SpriteRenderer>();
        shimmer.sprite = BlockArt.GetCustom(block.Shape, "Shimmer", Color.white, Color.white, Color.white, cell, 0.06f, gloss: true);
        shimmer.sortingOrder = sortingOrder + 1;

        AddHalo(MechanicVisual.CenterCellPosition(block), cell * 0.9f, sortingOrder + 3);
    }

    // Cửa phép: chỉ có sao loé + quầng sáng quanh ngôi sao
    public void InitDoor(Vector3 localCenter, float cellWorld, float length, bool horizontal, int sortingOrder)
    {
        cell = cellWorld;
        order = sortingOrder;
        int n = Mathf.Max(1, Mathf.RoundToInt(length));
        for (int i = 0; i < n; i++)
        {
            float u = (i - (n - 1) * 0.5f) * cell;
            spots.Add(localCenter + (horizontal ? new Vector3(u, 0f, 0f) : new Vector3(0f, u, 0f)));
        }
        AddHalo(localCenter, cell * 0.7f, sortingOrder + 2);
    }

    private void AddHalo(Vector3 localPos, float size, int sortingOrder)
    {
        SpriteRenderer sr = MechanicVisual.AddSprite(transform, "Mech_Halo", FxSprites.Dot, localPos, size, sortingOrder);
        sr.color = new Color(1f, 0.9f, 0.45f, 0.45f);
        halo = sr.transform;
        Vector3 s = halo.localScale;
        halo.DOScale(s * 1.25f, 0.8f).SetEase(DOEase.InOutSine).SetLoops(-1, LoopType.Yoyo);
        sr.DOFade(0.15f, 0.8f).SetEase(DOEase.InOutSine).SetLoops(-1, LoopType.Yoyo);
    }

    private void Update()
    {
        // 1. Ánh cầu vồng: đổi màu (hue) chậm, độ đậm dao động 0.12..0.3
        if (shimmer != null)
        {
            Color c = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.15f, 1f), 0.45f, 1f);
            c.a = 0.12f + 0.18f * (0.5f + 0.5f * Mathf.Sin(Time.time * 2.2f));
            shimmer.color = c;
        }

        // 2. Sao loé: cứ ~0.12s một ngôi
        if (Time.time < nextTwinkle || spots.Count == 0) return;
        nextTwinkle = Time.time + Random.Range(0.08f, 0.16f);
        Twinkle();
    }

    private void Twinkle()
    {
        Vector3 local = spots[Random.Range(0, spots.Count)] + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.4f, 0.4f), 0f) * cell;
        float size = cell * Random.Range(0.18f, 0.32f);
        int top = baseRenderer != null ? baseRenderer.sortingOrder + 5 : order + 4;
        SpriteRenderer sr = MechanicVisual.AddSprite(transform, "Twinkle", FxSprites.Twinkle, local, size, top);
        sr.color = GlitterColors[Random.Range(0, GlitterColors.Length)];
        Transform t = sr.transform;
        Vector3 full = t.localScale;
        t.localScale = Vector3.zero;
        float life = Random.Range(0.35f, 0.6f);

        DOTween.Sequence().SetTarget(t)
            .Append(t.DOScale(full, life * 0.4f).SetEase(DOEase.OutBack))
            .Join(t.DOLocalRotate(new Vector3(0f, 0f, 90f), life, RotateMode.LocalAxisAdd))
            .Append(t.DOScale(0f, life * 0.6f).SetEase(DOEase.InQuad))
            .OnComplete(() => Destroy(t.gameObject));
    }

    private void OnDestroy()
    {
        if (halo != null) { halo.DOKill(); var sr = halo.GetComponent<SpriteRenderer>(); if (sr != null) sr.DOKill(); }
    }
}
