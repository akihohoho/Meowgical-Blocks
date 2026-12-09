using System;
using DG.Tweening;
using UnityEngine;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng

// "Cảm giác" của 1 block: nhấc lên, kéo mượt, thả xuống nảy, va chạm, thở nhẹ khi nghỉ, chui vào cửa.
// BlockInstance tự gắn script này lúc tạo block.
//
// Cách làm: script giữ vài con số (vị trí đích, độ nhấc, độ lệch khi va, tỉ lệ co giãn) rồi mỗi khung hình
// ghép chúng lại thành vị trí + scale thật của block. DOTween chỉ tween các con số này,
// nên nhiều hiệu ứng chạy cùng lúc (vừa nhấc vừa thở vừa va) không giành nhau.
public class BlockFeel : MonoBehaviour
{
    private EffectsConfig cfg;
    private float cell;                 // 1 ô = bao nhiêu đơn vị world

    private Vector3 target;             // Ô lưới block đang đứng (logic đặt)
    private bool hasTarget;             // Chưa có thì lấy vị trí hiện tại (BlockSpawn đặt vị trí sau khi Init)
    private Vector3 bumpOffset;         // Lệch tạm khi va chạm
    private float lift;                 // 0 = nằm, 1 = đang nhấc
    private Vector3 squash = Vector3.one;
    private float breathePhase;
    private bool eating;                // Đang chui vào cửa: tween điều khiển trực tiếp, Update đứng ngoài
    private float lastBump = -99f;

    private SpriteRenderer shadow;
    private SpriteRenderer ghost;       // Figma "viền hiện ô sẽ đáp": bản mờ của khối nằm ở ô đích khi đang kéo
    private BlockInstance block;
    private Vector3 ghostScale = Vector3.one;   // Scale gốc của hình khối (ô không vuông thì khác 1)
    private static readonly Color ShadowColor = new Color(0.36f, 0.25f, 0.16f);   // Nâu ấm như Figma (không đen)
    private BlockMechanic mechanic;     // Khối phép thì để lại vệt lấp lánh khi kéo
    private float nextSparkle;
    private bool intro;                 // Đang rơi vào bàn lúc bắt đầu level
    private Vector3 lastPos;            // Để tính vận tốc => nghiêng + dài ra khi kéo nhanh
    private Vector3 velocity;           // Vận tốc đã làm mượt (ô/giây)
    private float lean;                 // Góc nghiêng hiện tại
    private float nextIdleHop;
    private bool manual;                // Booster Magnet đang kéo khối bay: tween điều khiển, Update đứng ngoài
    private bool highlighted;           // Booster đang chờ chọn: khối chọn được phập phồng

    public void Init(float cellWorld, Sprite art, SpriteRenderer sortingFrom)
    {
        cfg = EffectsConfig.Current;
        cell = cellWorld;
        breathePhase = UnityEngine.Random.value * Mathf.PI * 2f;   // Mỗi block thở lệch nhịp nhau
        nextIdleHop = Time.time + UnityEngine.Random.Range(cfg.idleHopWait.x, cfg.idleHopWait.y);

        // Bóng đổ: cùng hình block, màu đen, nằm sau block, chỉ hiện khi nhấc
        var go = new GameObject("Shadow");
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);
        go.transform.localScale = sortingFrom.transform.localScale;
        shadow = go.AddComponent<SpriteRenderer>();
        shadow.sprite = art;
        shadow.color = new Color(0f, 0f, 0f, 0f);
        shadow.sortingLayerID = sortingFrom.sortingLayerID;
        shadow.sortingOrder = sortingFrom.sortingOrder - 2;
        shadow.enabled = false;

        // Ô sẽ đáp: tạo object, hình vẽ lúc nhấc (màu khối có thể đổi do Layer)
        block = GetComponent<BlockInstance>();
        var g = new GameObject("LandingGhost");
        g.layer = gameObject.layer;
        g.transform.SetParent(transform, false);
        g.transform.localScale = sortingFrom.transform.localScale;
        ghostScale = sortingFrom.transform.localScale;
        ghost = g.AddComponent<SpriteRenderer>();
        ghost.sortingLayerID = sortingFrom.sortingLayerID;
        ghost.sortingOrder = sortingFrom.sortingOrder - 3;
        ghost.enabled = false;
    }

    // BlockInstance.MoveBlock gọi: block sẽ trượt mượt tới đây
    public void SetTarget(Vector3 worldPos)
    {
        target = worldPos;
        hasTarget = true;
    }

    // Đặt luôn, không trượt (lúc mới tạo block)
    public void Snap(Vector3 worldPos)
    {
        target = worldPos;
        hasTarget = true;
        transform.position = worldPos;
    }

    // Nhấc lên: to 1.06, cao lên một chút, bóng đổ hiện ra. Thả xuống: bẹp-giãn rồi về như cũ + bụi
    public void Lift(bool up)
    {
        if (eating) return;
        if (up) RefreshGhost();
        DOTween.Kill(this, "lift");
        DOTween.To(() => lift, v => lift = v, up ? 1f : 0f, cfg.liftTime)
            .SetEase(up ? DOEase.OutBack : DOEase.OutQuad).SetId("lift").SetTarget(this);

        if (!up) Land();
    }

    private void Land()
    {
        DOTween.Kill(this, "squash");
        float half = cfg.dropTime * 0.5f;
        DOTween.Sequence().SetId("squash").SetTarget(this)
            .Append(TweenSquash(new Vector3(cfg.dropSquash.x, cfg.dropSquash.y, 1f), half * 0.6f))
            .Append(TweenSquash(new Vector3(cfg.dropStretch.x, cfg.dropStretch.y, 1f), half * 0.7f))
            .Append(TweenSquash(Vector3.one, half * 0.7f));

        // Bụi bay ra 2 bên ở chân block
        Vector3 foot = target + Vector3.down * cell * 0.4f;
        int dust = UnityEngine.Random.Range(cfg.dustMin, cfg.dustMax + 1);
        FxSprites.Burst(FxSprites.Dot, foot, dust, cell * 0.12f, cell * 0.45f, new Color(1f, 0.97f, 0.9f, 0.85f),
            SortingTop(), 0.35f, 160f, 90f);
    }

    // Va vào block khác / tường: bẹp theo hướng va, lùi lại 1 chút, vài ngôi sao nhỏ
    public void Bump(Vector2Int direction)
    {
        if (eating || Time.time - lastBump < cfg.bumpCooldown) return;
        lastBump = Time.time;

        Vector3 dir = new Vector3(direction.x, direction.y, 0f).normalized;
        bool horizontal = direction.x != 0;
        Vector3 hit = horizontal ? new Vector3(cfg.bumpSquash, 2f - cfg.bumpSquash, 1f) : new Vector3(2f - cfg.bumpSquash, cfg.bumpSquash, 1f);

        DOTween.Kill(this, "squash");
        DOTween.Sequence().SetId("squash").SetTarget(this)
            .Append(TweenSquash(hit, cfg.bumpTime * 0.4f))
            .Append(TweenSquash(Vector3.one, cfg.bumpTime * 0.6f).SetEase(DOEase.OutBack));

        DOTween.Kill(this, "bump");
        bumpOffset = Vector3.zero;
        DOTween.Sequence().SetId("bump").SetTarget(this)
            .Append(DOTween.To(() => bumpOffset, v => bumpOffset = v, -dir * cfg.bumpDistance * cell, cfg.bumpTime * 0.4f))
            .Append(DOTween.To(() => bumpOffset, v => bumpOffset = v, Vector3.zero, cfg.bumpTime * 0.6f).SetEase(DOEase.OutBack));

        Vector3 edge = transform.position + dir * cell * 0.5f;
        FxSprites.Burst(FxSprites.Star, edge, cfg.bumpStars, cell * 0.16f, cell * 0.35f, new Color(1f, 0.85f, 0.42f),
            SortingTop(), 0.3f, 120f, Mathf.Atan2(-dir.y, -dir.x) * Mathf.Rad2Deg);
    }

    // Block bị block khác va vào: rung nhẹ ±2px 3 lần
    public void Shake()
    {
        if (eating) return;
        DOTween.Kill(this, "bump");
        float d = cell * 0.04f, t = 0.03f;
        DOTween.Sequence().SetId("bump").SetTarget(this)
            .Append(DOTween.To(() => bumpOffset, v => bumpOffset = v, Vector3.right * d, t))
            .Append(DOTween.To(() => bumpOffset, v => bumpOffset = v, Vector3.left * d, t * 2f))
            .Append(DOTween.To(() => bumpOffset, v => bumpOffset = v, Vector3.right * d, t * 2f))
            .Append(DOTween.To(() => bumpOffset, v => bumpOffset = v, Vector3.left * d, t * 2f))
            .Append(DOTween.To(() => bumpOffset, v => bumpOffset = v, Vector3.zero, t));
    }

    // Bring the leading edge to the aperture, then compress towards that fixed edge.
    public void PlayEat(DoorInstance door, Action onDone, Action onArrive = null)
    {
        eating = true;
        DOTween.Kill(this);
        transform.DOKill();
        if (shadow != null) shadow.enabled = false;
        if (ghost != null) ghost.enabled = false;

        var visual = transform.Find("MergedVisual").GetComponent<SpriteRenderer>();
        Bounds shape = visual.sprite.bounds;
        Vector3 normal = door.ExitNormal;
        Vector3 tangent = new Vector3(-normal.y, normal.x, 0f);
        Vector3 center = Vector3.Scale(shape.center, visual.transform.localScale);
        Vector3 extents = Vector3.Scale(shape.extents, visual.transform.localScale);
        Vector3 halfGap = new Vector3(cell, block.CellSize * block.CellDistance.y, 0f) * (BlockArt.Gap * 0.5f);
        Vector3 halfFace = extents - halfGap;
        Vector3 contactOffset = center + Vector3.Scale(normal, halfFace);
        Vector3 mouth = door.MouthPosition;
        float blockHalfWidth = Mathf.Abs(Vector3.Dot(extents, new Vector3(Mathf.Abs(tangent.x), Mathf.Abs(tangent.y), 0f)));
        float lane = Mathf.Max(0f, door.OpeningLength * 0.5f - blockHalfWidth);
        Vector3 alignedCenter = target + ParentVector(center);
        float across = Mathf.Clamp(Vector3.Dot(alignedCenter - mouth, tangent), -lane, lane);
        Vector3 contact = mouth + tangent * across;
        contact.z = transform.position.z;

        Vector3 snapPosition = contact - ParentVector(contactOffset);
        float approach = Mathf.Clamp(Vector3.Distance(transform.position, snapPosition) / (cell * 8f), 0.08f, 0.24f);
        float dissolveTime = Mathf.Max(0.28f, cfg.eatTime * 1.35f);
        SpriteRenderer[] layers = GetComponentsInChildren<SpriteRenderer>();
        float[] baseAlpha = new float[layers.Length];
        for (int i = 0; i < layers.Length; i++) baseAlpha[i] = layers[i].color.a;
        ParticleSystem particles = BlockDissolveParticles.Create(transform.parent, visual, cell);
        int emitted = 0;
        const int totalParticles = 28;

        DOTween.Sequence().SetTarget(transform)
            .Append(transform.DOMove(snapPosition, approach).SetEase(DOEase.OutQuad))
            .Join(transform.DOScale(Vector3.one, approach).SetEase(DOEase.OutQuad))
            .Join(transform.DOLocalRotate(Vector3.zero, approach))
            .AppendCallback(() => onArrive?.Invoke())
            .Append(DOVirtual.Float(0f, 1f, dissolveTime, progress =>
            {
                float sink = Mathf.Lerp(1f, 0.015f, progress);
                float width = Mathf.Lerp(1f, cfg.eatEndScale, progress);
                Vector3 scale = normal.x != 0f ? new Vector3(sink, width, 1f) : new Vector3(width, sink, 1f);
                transform.localScale = scale;
                transform.position = contact - ParentVector(Vector3.Scale(contactOffset, scale));
                float opacity = 1f - Mathf.SmoothStep(0f, 1f, progress);
                for (int i = 0; i < layers.Length; i++)
                {
                    if (layers[i] == null || !layers[i].enabled) continue;
                    Color color = layers[i].color;
                    color.a = baseAlpha[i] * opacity;
                    layers[i].color = color;
                }

                int desired = Mathf.CeilToInt(progress * totalParticles);
                while (particles != null && emitted < desired)
                {
                    Vector2Int tile = block.Shape[UnityEngine.Random.Range(0, block.Shape.Count)];
                    float cellY = block.CellSize * block.CellDistance.y;
                    Vector2 offset = UnityEngine.Random.insideUnitCircle * 0.36f;
                    Vector3 point = transform.TransformPoint(new Vector3((tile.x + offset.x) * cell, (tile.y + offset.y) * cellY, 0f));
                    BlockDissolveParticles.Emit(particles, point, contact, cell, BlockArt.Base(block.ColorType));
                    emitted++;
                }
            }).SetEase(DOEase.InQuad))
            .OnComplete(() =>
            {
                if (particles != null) Destroy(particles.gameObject, 0.55f);
                onDone?.Invoke();
            });
    }

    private Vector3 ParentVector(Vector3 vector) =>
        transform.parent != null ? transform.parent.TransformVector(vector) : vector;

    private void Update()
    {
        if (eating || intro || manual || cfg == null) return;
        if (!hasTarget) { target = transform.position; hasTarget = true; lastPos = target; }

        // Trượt mượt tới ô đích (lerp không phụ thuộc FPS)
        float k = 1f - Mathf.Pow(1f - cfg.followLerp, Time.deltaTime * 60f);
        Vector3 basePos = Vector3.Lerp(transform.position - LiftOffset() - bumpOffset, target, k);
        transform.position = basePos + LiftOffset() + bumpOffset;

        // Vận tốc (làm mượt) => kéo nhanh thì khối nghiêng theo hướng đi + dài ra theo trục đi (như thạch)
        Vector3 v = (basePos - lastPos) / Mathf.Max(Time.deltaTime, 0.0001f) / cell;
        lastPos = basePos;
        velocity = Vector3.Lerp(velocity, v, 1f - Mathf.Pow(0.001f, Time.deltaTime * 4f));
        float speed = Mathf.Clamp01(velocity.magnitude / 12f);
        float targetLean = -Mathf.Clamp(velocity.x / 12f, -1f, 1f) * cfg.leanAngle * Mathf.Clamp01(lift);
        lean = Mathf.Lerp(lean, targetLean, 1f - Mathf.Pow(0.001f, Time.deltaTime * 3f));
        if (DOTween.IsTweening(transform) == false) transform.localRotation = Quaternion.Euler(0f, 0f, lean);
        bool movingX = Mathf.Abs(velocity.x) >= Mathf.Abs(velocity.y);
        float st = cfg.moveStretch * speed;
        Vector3 moveStretch = movingX ? new Vector3(1f + st, 1f - st * 0.6f, 1f) : new Vector3(1f - st * 0.6f, 1f + st, 1f);

        // Nằm yên lâu: thỉnh thoảng nhún dẻo 1 cái cho có sức sống
        if (lift < 0.01f && Time.time >= nextIdleHop)
        {
            nextIdleHop = Time.time + UnityEngine.Random.Range(cfg.idleHopWait.x, cfg.idleHopWait.y);
            IdleHop();
        }

        // Scale = nhấc * bẹp/giãn * dài theo tốc độ * thở (chỉ thở khi đang nằm yên)
        float breathe = 1f + cfg.breatheAmount * (1f - lift) * Mathf.Sin(Time.time * Mathf.PI * 2f / cfg.breathePeriod + breathePhase);
        float liftScale = Mathf.LerpUnclamped(1f, cfg.liftScale, lift);
        if (highlighted) liftScale *= 1.03f + 0.03f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2.4f);
        transform.localScale = Vector3.Scale(new Vector3(squash.x, squash.y, 1f), moveStretch) * liftScale * breathe;

        // Khối phép: vệt sao lấp lánh khi đang kéo
        if (lift > 0.5f && Time.time >= nextSparkle)
        {
            if (mechanic == null) mechanic = GetComponent<BlockMechanic>();
            if (mechanic != null && mechanic.IsMagic)
            {
                nextSparkle = Time.time + 0.06f;
                FxSprites.Burst(FxSprites.Star, transform.position, 1, cell * 0.14f, cell * 0.25f, new Color(1f, 0.9f, 0.5f), SortingTop(), 0.45f);
            }
        }

        // Bóng đổ (Figma bước 1): bóng nâu mờ cùng hình khối, lệch xuống dưới rõ ràng khi nhấc
        if (shadow != null)
        {
            float lk = Mathf.Clamp01(lift);
            shadow.enabled = lk > 0.01f;
            Color c = ShadowColor;
            c.a = cfg.shadowAlpha * lk;
            shadow.color = c;
            shadow.transform.position = transform.position - LiftOffset() + Vector3.down * cell * 0.2f * lk;
            shadow.transform.localScale = ghostScale * 0.98f;   // Bóng nhỏ hơn khối 1 chút
        }

        // Ô sẽ đáp (Figma bước 2): chỉ hiện khi khối đang được kéo và chưa tới ô đích
        if (ghost != null)
        {
            float far = Mathf.Clamp01(Vector3.Distance(transform.position - LiftOffset() - bumpOffset, target) / (cell * 0.35f));
            float a = Mathf.Clamp01(lift) * far;
            ghost.enabled = a > 0.01f;
            ghost.color = new Color(1f, 1f, 1f, a);
            ghost.transform.position = target;
            ghost.transform.rotation = Quaternion.identity;
        }
    }

    public void SetHighlight(bool on) => highlighted = on;

    // Booster Magnet: khối rung lên (bị nam châm hút) rồi bay vèo tới chỗ "to", tới nơi gọi onArrive
    public void FlyTo(Vector3 to, float time, Action onArrive)
    {
        manual = true;
        highlighted = false;
        DOTween.Kill(this);
        transform.DOKill();
        if (ghost != null) ghost.enabled = false;
        if (shadow != null) shadow.enabled = false;
        transform.localRotation = Quaternion.identity;
        Vector3 dir = (to - transform.position).normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        DOTween.Sequence().SetTarget(transform)
            .Append(transform.DOShakePosition(0.25f, cell * 0.06f, 30))                          // Bị hút: rung
            .Join(transform.DOScale(transform.localScale * 1.08f, 0.25f))
            .Append(transform.DOMove(to, time).SetEase(DOEase.InBack, 1.3f))                    // Lùi nhẹ lấy đà rồi bay
            .Join(transform.DOScale(new Vector3(1.12f, 0.9f, 1f), time))                        // Dài ra khi bay
            .OnComplete(() =>
            {
                target = to;
                onArrive?.Invoke();
            });
    }

    // Nhún dẻo khi nằm yên: bẹp xuống - vươn lên - về, rất nhẹ
    private void IdleHop()
    {
        if (DOTween.IsTweening(this)) return;   // Đang có hiệu ứng khác thì thôi
        float h = cfg.idleHop;
        DOTween.Sequence().SetId("squash").SetTarget(this)
            .Append(TweenSquash(new Vector3(1f + h, 1f - h, 1f), 0.12f))
            .Append(TweenSquash(new Vector3(1f - h * 0.6f, 1f + h * 0.8f, 1f), 0.14f))
            .Append(TweenSquash(Vector3.one, 0.25f).SetEase(DOEase.OutBack));
        Transform paw = transform.Find("Paw");
        if (paw != null && !DOTween.IsTweening(paw)) paw.DOPunchRotation(new Vector3(0f, 0f, 15f), 0.45f, 6, 0.5f);   // Dấu chân vẫy nhẹ
    }

    // Booster Shuffle: block bay lên (nhỏ lại, xoay 1 vòng) trong lúc trượt tới chỗ mới, rồi đáp xuống bẹp nhẹ.
    // Gọi ngay sau MoveBlock (đích mới đã đặt), Update lo phần trượt, ở đây chỉ lo "nhảy" + xoay.
    public void ShuffleHop()
    {
        if (eating) return;
        float t = cfg.shuffleSpinTime;
        DOTween.Kill(this, "lift");
        DOTween.Kill(this, "squash");
        transform.DOKill();
        transform.localRotation = Quaternion.identity;

        // Nhấc cao gấp đôi bình thường rồi hạ => đường bay hơi cong
        DOTween.Sequence().SetId("lift").SetTarget(this)
            .Append(DOTween.To(() => lift, v => lift = v, 2f, t * 0.5f).SetEase(DOEase.OutQuad))
            .Append(DOTween.To(() => lift, v => lift = v, 0f, t * 0.5f).SetEase(DOEase.InQuad))
            .OnComplete(Land);
        DOTween.Sequence().SetId("squash").SetTarget(this)
            .Append(TweenSquash(Vector3.one * cfg.shuffleScale, t * 0.5f))
            .Append(TweenSquash(Vector3.one, t * 0.5f));
        transform.DOLocalRotate(new Vector3(0f, 0f, 360f), t, RotateMode.FastBeyond360).SetEase(DOEase.InOutQuad);
    }

    // Booster Wand vừa xoá cơ chế: block phình 1.2 rồi về 1 + loé sao
    public void Pop()
    {
        if (eating) return;
        DOTween.Kill(this, "squash");
        DOTween.Sequence().SetId("squash").SetTarget(this)
            .Append(TweenSquash(Vector3.one * 1.2f, 0.1f))
            .Append(TweenSquash(Vector3.one, 0.25f).SetEase(DOEase.OutBack));
        FxSprites.Burst(FxSprites.Star, transform.position, 8, cell * 0.18f, cell * 0.8f, new Color(1f, 0.9f, 0.5f), SortingTop(), 0.45f);
    }

    // Đầu level: block rơi từ trên xuống ô của mình (trễ delay giây) rồi bẹp nhẹ khi chạm bàn
    public void DropIn(float delay)
    {
        if (!hasTarget) { target = transform.position; hasTarget = true; }
        intro = true;
        Vector3 landPos = target;
        Vector3 fullScale = transform.localScale;
        transform.position = landPos + Vector3.up * cell * 1.5f;
        transform.localScale = Vector3.zero;   // Ẩn tới lượt rơi

        DOTween.Sequence().SetTarget(this)
            .AppendInterval(delay)
            .AppendCallback(() => transform.localScale = fullScale)
            .Append(transform.DOMove(landPos, 0.25f).SetEase(DOEase.InQuad))
            .OnComplete(() =>
            {
                intro = false;
                Land();
            });
    }

    // Vẽ lại bản mờ theo màu hiện tại của khối: nền màu khối rất nhạt + viền đậm
    private void RefreshGhost()
    {
        if (ghost == null || block == null) return;
        BlockArt.GetColors(block.ColorType, out _, out Color bottom, out Color stroke);
        Color fill = bottom; fill.a = 0.35f;
        ghost.sprite = BlockArt.GetCustom(block.Shape, "Ghost_" + block.ColorType, fill, fill, stroke, cell);
    }

    private Vector3 LiftOffset() => Vector3.up * cfg.liftHeight * cell * lift;

    private Tween TweenSquash(Vector3 to, float time) =>
        DOTween.To(() => squash, v => squash = v, to, time).SetEase(DOEase.OutQuad);

    private int SortingTop()
    {
        var sr = GetComponentInChildren<SpriteRenderer>();
        return sr != null ? sr.sortingOrder + 60 : 100;
    }

    private void OnDestroy()
    {
        DOTween.Kill(this);
        transform.DOKill();
    }
}
