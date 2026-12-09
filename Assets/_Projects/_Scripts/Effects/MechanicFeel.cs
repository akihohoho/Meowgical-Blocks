using DG.Tweening;
using UnityEngine;
using DOEase = DG.Tweening.Ease;   // Project đã có class Ease riêng

// Hiệu ứng cho các cơ chế (băng, chìa/khoá, lớp, trục, phép). Toàn hàm tĩnh, gọi từ BlockMechanic / DoorMechanic / MechanicManager.
public static class MechanicFeel
{
    private static readonly Color IceShard = new Color(0.85f, 0.95f, 1f, 0.95f);
    private static readonly Color Sparkle = new Color(1f, 0.88f, 0.45f);

    // Băng vẫn kín khi giảm số, chỉ văng các mảnh nhỏ bên ngoài.
    public static void IceTick(Transform number, Vector3 worldPos, float cell, int sorting, int sortingLayer)
    {
        Sfx.Play(SfxType.IceCrack, worldPos);
        EmitIce(worldPos, cell, sorting, sortingLayer, false);
        if (number == null) return;
        number.DOKill(true);
        Vector3 scale = number.localScale;
        number.localScale = scale * 1.4f;
        number.DOScale(scale, 0.25f).SetEase(DOEase.OutBack);
    }

    public static void IceBreak(Vector3 worldPos, float cell, int sorting, int sortingLayer)
    {
        Sfx.Play(SfxType.IceBreak, worldPos);
        EmitIce(worldPos, cell, sorting, sortingLayer, true);
    }

    private static Material iceMaterial;

    private static void EmitIce(Vector3 position, float cell, int sorting, int sortingLayer, bool breaking)
    {
        var obj = new GameObject("Ice Shards");
        obj.transform.position = position;
        var system = obj.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.75f;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = cell * 0.38f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, breaking ? 0.67f : 0.46f);
        main.startSize = new ParticleSystem.MinMaxCurve(cell * 0.055f, cell * (breaking ? 0.24f : 0.15f));
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        var rotation = system.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-3f, 4f);
        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.35f), new GradientAlphaKey(0f, 1f) });
        fade.color = new ParticleSystem.MinMaxGradient(gradient);

        if (iceMaterial == null)
            iceMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = FxSprites.Shard.texture };
        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.sortingLayerID = sortingLayer;
        renderer.sortingOrder = sorting + 10;
        renderer.sharedMaterial = iceMaterial;
        system.Play();
        int count = breaking ? 24 : 9;
        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            var particle = new ParticleSystem.EmitParams
            {
                position = position + (Vector3)(direction * Random.Range(0.08f, 0.28f) * cell),
                velocity = (Vector3)((direction + Vector2.up * 0.4f) * Random.Range(0.65f, breaking ? 2.8f : 1.6f) * cell),
                startColor = Color.Lerp(IceShard, Color.white, Random.value)
            };
            system.Emit(particle, 1);
        }
    }
    // Chìa bay theo đường cong từ khối chìa tới ổ khoá
    public static void KeyFly(Sprite key, Vector3 from, Vector3 to, float cell, int sorting)
    {
        if (key == null) return;
        Sfx.Play(SfxType.KeyCollect, from);
        SpriteRenderer sr = FxSprites.Spawn(key, from, 1f, Color.white, sorting + 20);
        float size = cell * 0.5f;
        sr.transform.localScale = Vector3.one * (size / sr.sprite.bounds.size.x);

        // Đường cong Bezier: điểm giữa nâng lên trên 1 ô
        Vector3 control = (from + to) * 0.5f + Vector3.up * cell * 1.2f;
        DOTween.To(() => 0f, k =>
            {
                float u = 1f - k;
                sr.transform.position = u * u * from + 2f * u * k * control + k * k * to;
                sr.transform.rotation = Quaternion.Euler(0, 0, k * 360f);
            }, 1f, 0.5f).SetEase(DOEase.InOutQuad).SetTarget(sr.transform)
            .OnComplete(() =>
            {
                FxSprites.Burst(FxSprites.Star, to, 4, cell * 0.12f, cell * 0.4f, Sparkle, sorting + 20, 0.3f);
                Object.Destroy(sr.gameObject);
            });
    }

    // Có thêm 1 chìa nhưng chưa đủ: ổ khoá nảy lên (chờ chìa bay tới)
    public static void LockTick(Transform lockBadge, float delay)
    {
        if (lockBadge == null) return;
        Sfx.PlayDelayed(SfxType.LockTick, lockBadge.position, delay);   // Kêu lúc chìa bay tới
        DOTween.Sequence().SetTarget(lockBadge)
            .AppendInterval(delay)
            .Append(lockBadge.DOPunchScale(lockBadge.localScale * 0.35f, 0.3f, 6, 0.5f))
            .Join(lockBadge.DOPunchRotation(new Vector3(0, 0, 12f), 0.3f, 8, 0.5f));
    }

    // Đủ chìa (Figma "khoá bật"): ổ khoá rung, phình lên rồi bật bay lên + mờ; ruy băng đứt rơi xuống 2 bên
    public static void Unlock(GameObject lockBadge, System.Collections.Generic.List<GameObject> ribbons, float delay, float cell, int sorting)
    {
        if (lockBadge == null) return;
        lockBadge.SetActive(true);   // Hiện lại để chạy hiệu ứng rồi mới tắt
        Transform t = lockBadge.transform;
        Sfx.PlayDelayed(SfxType.Unlock, t.position, delay + 0.25f);   // Kêu đúng lúc ổ khoá bật
        Vector3 s = t.localScale;
        Vector3 p = t.localPosition;
        var renderers = lockBadge.GetComponentsInChildren<Renderer>();
        DOTween.Sequence().SetTarget(t)
            .AppendInterval(delay)
            .Append(t.DOShakeRotation(0.25f, new Vector3(0, 0, 18f), 20))
            .Append(t.DOScale(s * 1.35f, 0.12f).SetEase(DOEase.OutQuad))
            .AppendCallback(() =>
            {
                FxSprites.Burst(FxSprites.Star, t.position, 8, cell * 0.16f, cell * 0.8f, Sparkle, sorting + 10, 0.45f);
                DropRibbons(ribbons, cell);
            })
            .Append(t.DOLocalMoveY(p.y + cell * 0.6f, 0.3f).SetEase(DOEase.OutQuad))
            .Join(t.DOScale(s * 0.5f, 0.3f).SetEase(DOEase.InQuad))
            .Join(DOTween.To(() => 1f, a => { foreach (Renderer r in renderers) SetAlpha(r, a); }, 0f, 0.3f))
            .OnComplete(() =>
            {
                lockBadge.SetActive(false);
                t.localScale = s;
                t.localPosition = p;
                t.localRotation = Quaternion.identity;
                foreach (Renderer r in renderers) SetAlpha(r, 1f);
            });
    }

    // Ruy băng rơi xuống, xoay nhẹ, mờ dần rồi tắt
    private static void DropRibbons(System.Collections.Generic.List<GameObject> ribbons, float cell)
    {
        if (ribbons == null) return;
        foreach (GameObject ribbon in ribbons)
        {
            if (ribbon == null) continue;
            Transform t = ribbon.transform;
            var sr = ribbon.GetComponent<SpriteRenderer>();
            Vector3 p = t.localPosition;
            Color c = sr.color;
            float spin = Random.Range(-30f, 30f);
            DOTween.Sequence().SetTarget(t)
                .Append(t.DOLocalMoveY(p.y - cell * 0.8f, 0.4f).SetEase(DOEase.InQuad))
                .Join(t.DOLocalRotate(new Vector3(0, 0, spin), 0.4f))
                .Join(sr.DOFade(0f, 0.4f))
                .OnComplete(() =>
                {
                    ribbon.SetActive(false);
                    t.localPosition = p;
                    t.localRotation = Quaternion.identity;
                    sr.color = c;
                });
        }
    }

    // Kéo sai trục: huy hiệu lắc ±10° hai lần
    public static void AxisWiggle(Transform badge)
    {
        if (badge == null || DOTween.IsTweening(badge)) return;
        badge.localRotation = Quaternion.identity;
        DOTween.Sequence().SetTarget(badge)
            .Append(badge.DOLocalRotate(new Vector3(0, 0, 10f), 0.05f))
            .Append(badge.DOLocalRotate(new Vector3(0, 0, -10f), 0.08f))
            .Append(badge.DOLocalRotate(new Vector3(0, 0, 10f), 0.08f))
            .Append(badge.DOLocalRotate(new Vector3(0, 0, -10f), 0.08f))
            .Append(badge.DOLocalRotate(Vector3.zero, 0.05f));
    }

    // Layer: "vỏ" màu lớp ngoài tách khỏi khối, bay vào miệng mèo ở cửa (thu nhỏ + mờ dần),
    // tới nơi thì mèo vui + thả tim. Khối thật thì lùi lại bàn với màu lớp trong.
    public static void LayerShellEat(Sprite shell, Transform block, DoorInstance door, int sorting)
    {
        Sfx.Play(SfxType.LayerPeel, block.position);
        var go = new GameObject("LayerShell");
        go.transform.position = block.position;
        go.transform.localScale = block.lossyScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = shell;
        sr.sortingOrder = sorting;

        // Không biết cửa: vỏ phồng lên rồi tan tại chỗ
        if (door == null)
        {
            DOTween.Sequence().SetTarget(go)
                .Append(go.transform.DOScale(block.lossyScale * 1.15f, 0.15f))
                .Join(sr.DOFade(0f, 0.3f))
                .OnComplete(() => Object.Destroy(go));
            return;
        }

        Transform cat = door.transform.Find("Cat");
        Vector3 mouth = cat != null ? cat.position : door.transform.position;
        DoorFeel doorFeel = door.GetComponent<DoorFeel>();

        DOTween.Sequence().SetTarget(go)
            .Append(go.transform.DOScale(block.lossyScale * 1.08f, 0.08f))                 // Bung ra khỏi khối
            .Append(go.transform.DOMove(mouth, 0.28f).SetEase(DOEase.InBack))               // Bị hút vào cửa
            .Join(go.transform.DOScale(block.lossyScale * 0.15f, 0.28f).SetEase(DOEase.InQuad))
            .Join(go.transform.DORotate(new Vector3(0, 0, 20f), 0.28f))
            .Insert(0.25f, sr.DOFade(0f, 0.11f))
            .OnComplete(() =>
            {
                if (doorFeel != null) doorFeel.Happy(ateBlock: true);
                Haptics.Light();
                Object.Destroy(go);
            });
    }

    // Lớp ngoài bị ăn: phụt bụi màu lớp ngoài, khối nảy nhẹ khi đổi màu
    public static void LayerPeel(Transform block, Color outer, float cell, int sorting)
    {
        FxSprites.Burst(FxSprites.Dot, block.position, 10, cell * 0.18f, cell * 0.8f, outer, sorting + 10, 0.4f);
        BlockFeel feel = block.GetComponent<BlockFeel>();
        if (feel != null) feel.Pop();   // Không punch transform trực tiếp vì BlockFeel ghi đè scale mỗi khung hình
    }

    private static void SetAlpha(Renderer renderer, float alpha)
    {
        if (renderer is SpriteRenderer sprite)
        {
            Color color = sprite.color;
            color.a = alpha;
            sprite.color = color;
            return;
        }
        if (renderer == null) return;
        var properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        properties.SetColor("_RendererColor", new Color(1f, 1f, 1f, alpha));
        renderer.SetPropertyBlock(properties);
    }
}
