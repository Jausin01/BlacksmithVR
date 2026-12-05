using UnityEngine;

namespace BlacksmithMap.Forge
{
    // Soft white puffs that rise, grow and fade.
    public class SteamEmitter
    {
        readonly ParticleSystem system;

        public SteamEmitter(Transform parent, Material material)
        {
            var root = new GameObject("Steam");
            root.transform.SetParent(parent, false);
            system = root.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.04f;   // rises
            main.maxParticles = 40;          // transparent quads are costly on Quest

            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;

            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 1f));

            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.enableGPUInstancing = false;
        }

        public void Puff(Vector3 point)
        {
            var offset = Random.insideUnitSphere * 0.06f;
            offset.y = 0.02f;

            var particle = new ParticleSystem.EmitParams
            {
                position = point + offset,
                velocity = new Vector3(Random.Range(-0.06f, 0.06f), Random.Range(0.25f, 0.45f),
                    Random.Range(-0.06f, 0.06f)),
                startColor = new Color(0.9f, 0.92f, 0.95f, 0.35f),
                startSize = Random.Range(0.18f, 0.3f),
                startLifetime = Random.Range(0.9f, 1.5f)
            };
            system.Emit(particle, 1);
        }
    }
}
