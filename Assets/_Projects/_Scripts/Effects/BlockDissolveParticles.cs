using UnityEngine;

internal static class BlockDissolveParticles
{
    private static Material material;

    internal static ParticleSystem Create(Transform parent, SpriteRenderer source, float cell)
    {
        var go = new GameObject("Block Dissolve");
        go.layer = source.gameObject.layer;
        go.transform.SetParent(parent, false);
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = system.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.48f);
        main.startSize = new ParticleSystem.MinMaxCurve(cell * 0.05f, cell * 0.14f);
        main.startSpeed = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 32;
        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;

        var opacity = system.colorOverLifetime;
        opacity.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.3f), new GradientAlphaKey(0f, 1f) });
        opacity.color = new ParticleSystem.MinMaxGradient(gradient);
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder + 1;
        if (material == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = source.sharedMaterial.shader;
            material = new Material(shader) { mainTexture = FxSprites.Dot.texture };
        }
        renderer.sharedMaterial = material;
        system.Play();
        return system;
    }

    internal static void Emit(ParticleSystem system, Vector3 point, Vector3 contact, float cell, Color color)
    {
        Vector2 drift = Random.insideUnitCircle * (cell * 0.75f);
        var particle = new ParticleSystem.EmitParams
        {
            position = point,
            velocity = (contact - point) * 2.4f + new Vector3(drift.x, drift.y, 0f),
            startColor = Color.Lerp(color, Color.white, Random.Range(0.2f, 0.7f))
        };
        system.Emit(particle, 1);
    }
}
