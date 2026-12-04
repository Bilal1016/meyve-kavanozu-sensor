using UnityEngine;

namespace MeyveKavanozu.Gameplay
{
    // Kodla kurulan, paylaşılan parçacık sistemi. Emit() ile tek tek parçacık basılır;
    // ParticleSystem parçacıkları sabit bir tamponda tutar (maxParticles) → havuz gibi, sıfır ayırma.
    public static class FxEmitter
    {
        public static ParticleSystem Create(Transform parent, string name, Material material, int sortingOrder,
            float gravity, int maxParticles, bool stretch, bool shrink, bool spin)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;           // hep oynar; emisyon kapalı, parçacıklar yalnızca Emit() ile
            main.playOnAwake = false;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = gravity;
            main.startSpeed = 0f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var emission = ps.emission;
            emission.enabled = false;   // yalnızca Emit() ile
            var shape = ps.shape;
            shape.enabled = false;

            // Ömrün sonunda solar
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            if (shrink)
            {
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f)));
            }
            if (spin)
            {
                var rol = ps.rotationOverLifetime;
                rol.enabled = true;
                rol.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = sortingOrder;
            if (stretch)
            {
                // Damlalar hız yönünde uzar
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.04f;
                r.lengthScale = 1f;
            }
            ps.Play();
            return ps;
        }
    }
}
