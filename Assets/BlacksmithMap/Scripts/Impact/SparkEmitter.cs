using UnityEngine;

namespace BlacksmithMap.Impact
{
    // One small particle system shared by every blow: sparks and chips.
    public class SparkEmitter
    {
        readonly ParticleSystem system;

        public SparkEmitter(Transform parent, Material material)
        {
            var root = new GameObject("Sparks");
            root.transform.SetParent(parent, false);
            system = root.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1f;
            main.maxParticles = 120;

            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;

            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.012f;
            renderer.lengthScale = 1.2f;
        }

        public void Burst(Vector3 point, Vector3 normal, Color color, int count, float speed, float size)
        {
            for (int i = 0; i < count; i++)
            {
                var particle = new ParticleSystem.EmitParams
                {
                    position = point + normal * 0.01f,
                    velocity = (normal + Random.insideUnitSphere * 0.9f).normalized * speed * Random.Range(0.5f, 1.2f),
                    startColor = color,
                    startSize = size * Random.Range(0.6f, 1.3f),
                    startLifetime = Random.Range(0.2f, 0.5f)
                };
                system.Emit(particle, 1);
            }
        }
    }
}
