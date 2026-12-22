using System.Collections.Generic;
using Salesforce.GSAR.Core;
using UnityEngine;

namespace Salesforce.GSAR.Unity
{
    /// <summary>
    /// Prototype spatial fire renderer. It is deliberately generated in code so the
    /// first build does not depend on external art assets. Production VFX should
    /// replace these particle systems after visual and performance validation.
    /// </summary>
    public sealed class FireVisualController : MonoBehaviour
    {
        [Header("Optional authored components")]
        [SerializeField] private ParticleSystem flames;
        [SerializeField] private ParticleSystem smoke;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private Light fireLight;
        [SerializeField] private AudioSource fireAudio;

        [Header("Presentation")]
        [SerializeField] private float maximumVisualIntensity = 100f;
        [SerializeField] private float responseSpeed = 5f;
        [SerializeField] private Vector3 localIncidentOffset = new Vector3(0f, 0.04f, 0f);

        private readonly List<Material> _runtimeMaterials = new List<Material>();
        private float _targetFire;
        private float _targetSmoke;
        private float _targetRisk;
        private float _currentFire;
        private float _currentSmoke;
        private float _currentRisk;

        public float CurrentFireIntensity => _currentFire;
        public float CurrentSmokeDensity => _currentSmoke;
        public float CurrentRisk => _currentRisk;

        private void Awake()
        {
            transform.localPosition = localIncidentOffset;
            EnsureVisuals();
        }

        private void OnEnable()
        {
            PlayIfAssigned(flames);
            PlayIfAssigned(smoke);
            PlayIfAssigned(sparks);
        }

        private void Update()
        {
            var blend = 1f - Mathf.Exp(-responseSpeed * Time.deltaTime);
            _currentFire = Mathf.Lerp(_currentFire, _targetFire, blend);
            _currentSmoke = Mathf.Lerp(_currentSmoke, _targetSmoke, blend);
            _currentRisk = Mathf.Lerp(_currentRisk, _targetRisk, blend);
            ApplyPresentation();
        }

        public void ApplyState(SimulationState state)
        {
            if (state == null) return;
            _targetFire = Read(state, "fireIntensity");
            _targetSmoke = Read(state, "smokeDensity");
            _targetRisk = Read(state, "victimRisk");
        }

        public void SetImmediate(float fireIntensity, float smokeDensity, float risk)
        {
            _targetFire = _currentFire = fireIntensity;
            _targetSmoke = _currentSmoke = smokeDensity;
            _targetRisk = _currentRisk = risk;
            ApplyPresentation();
        }

        private void EnsureVisuals()
        {
            if (flames == null)
                flames = CreateFlames();
            if (smoke == null)
                smoke = CreateSmoke();
            if (sparks == null)
                sparks = CreateSparks();
            if (fireLight == null)
                fireLight = CreateLight();
            if (fireAudio == null)
            {
                fireAudio = gameObject.GetComponent<AudioSource>();
                if (fireAudio == null)
                    fireAudio = gameObject.AddComponent<AudioSource>();
                fireAudio.loop = true;
                fireAudio.playOnAwake = false;
                fireAudio.spatialBlend = 1f;
                fireAudio.rolloffMode = AudioRolloffMode.Logarithmic;
                fireAudio.minDistance = 0.4f;
                fireAudio.maxDistance = 8f;
            }
        }

        private void ApplyPresentation()
        {
            var fire01 = Mathf.Clamp01(_currentFire / maximumVisualIntensity);
            var smoke01 = Mathf.Clamp01(_currentSmoke / maximumVisualIntensity);
            var risk01 = Mathf.Clamp01(_currentRisk / maximumVisualIntensity);

            if (flames != null)
            {
                var emission = flames.emission;
                emission.rateOverTime = Mathf.Lerp(5f, 95f, fire01);
                var main = flames.main;
                main.startSize = new ParticleSystem.MinMaxCurve(
                    Mathf.Lerp(0.06f, 0.18f, fire01),
                    Mathf.Lerp(0.12f, 0.34f, fire01));
                main.startSpeed = new ParticleSystem.MinMaxCurve(
                    Mathf.Lerp(0.18f, 0.5f, fire01),
                    Mathf.Lerp(0.45f, 1.25f, fire01));
            }

            if (smoke != null)
            {
                var emission = smoke.emission;
                emission.rateOverTime = Mathf.Lerp(2f, 48f, smoke01);
                var main = smoke.main;
                main.startSize = new ParticleSystem.MinMaxCurve(
                    Mathf.Lerp(0.12f, 0.35f, smoke01),
                    Mathf.Lerp(0.25f, 0.85f, smoke01));
                main.startLifetime = new ParticleSystem.MinMaxCurve(
                    Mathf.Lerp(1.5f, 3f, smoke01),
                    Mathf.Lerp(2.5f, 6f, smoke01));
            }

            if (sparks != null)
            {
                var emission = sparks.emission;
                emission.rateOverTime = Mathf.Lerp(0f, 20f, fire01 * fire01);
            }

            if (fireLight != null)
            {
                var flicker = 0.88f + Mathf.PerlinNoise(Time.time * 7.5f, 0.31f) * 0.22f;
                fireLight.intensity = Mathf.Lerp(0.15f, 4.6f, fire01) * flicker;
                fireLight.range = Mathf.Lerp(0.5f, 4.5f, Mathf.Max(fire01, risk01 * 0.55f));
                fireLight.color = Color.Lerp(
                    new Color(1f, 0.28f, 0.04f),
                    new Color(1f, 0.7f, 0.22f),
                    Mathf.PerlinNoise(Time.time * 3f, 0.9f));
            }

            if (fireAudio != null && fireAudio.clip != null)
            {
                fireAudio.volume = Mathf.Lerp(0f, 0.9f, fire01);
                fireAudio.pitch = Mathf.Lerp(0.88f, 1.08f, fire01);
                if (fire01 > 0.02f && !fireAudio.isPlaying)
                    fireAudio.Play();
                else if (fire01 <= 0.02f && fireAudio.isPlaying)
                    fireAudio.Stop();
            }
        }

        private ParticleSystem CreateFlames()
        {
            var system = CreateParticleSystem("Flames");
            system.transform.localPosition = Vector3.zero;

            var main = system.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.26f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.14f, 0.01f, 0.95f),
                new Color(1f, 0.86f, 0.18f, 0.95f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 350;

            var emission = system.emission;
            emission.rateOverTime = 20f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.18f;
            shape.angle = 9f;
            shape.length = 0.08f;

            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = CreateGradient(
                new Color(1f, 0.92f, 0.3f, 0.95f),
                new Color(1f, 0.18f, 0.01f, 0.82f),
                new Color(0.2f, 0.02f, 0f, 0f));

            ConfigureRenderer(system, new Color(1f, 0.28f, 0.02f, 0.95f), true);
            system.Play();
            return system;
        }

        private ParticleSystem CreateSmoke()
        {
            var system = CreateParticleSystem("Smoke");
            system.transform.localPosition = new Vector3(0f, 0.08f, 0f);

            var main = system.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.55f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.12f, 0.12f, 0.12f, 0.3f),
                new Color(0.52f, 0.52f, 0.52f, 0.18f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 450;

            var emission = system.emission;
            emission.rateOverTime = 8f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.22f;
            shape.angle = 15f;
            shape.length = 0.12f;

            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.18f;
            noise.frequency = 0.32f;
            noise.scrollSpeed = 0.25f;

            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = CreateGradient(
                new Color(0.12f, 0.12f, 0.12f, 0.35f),
                new Color(0.35f, 0.35f, 0.35f, 0.25f),
                new Color(0.65f, 0.65f, 0.65f, 0f));

            ConfigureRenderer(system, new Color(0.25f, 0.25f, 0.25f, 0.3f), false);
            system.Play();
            return system;
        }

        private ParticleSystem CreateSparks()
        {
            var system = CreateParticleSystem("Sparks");
            system.transform.localPosition = new Vector3(0f, 0.06f, 0f);

            var main = system.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.025f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.35f, 0.02f, 1f),
                new Color(1f, 0.95f, 0.25f, 1f));
            main.gravityModifier = 0.18f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;

            var emission = system.emission;
            emission.rateOverTime = 4f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.2f;

            ConfigureRenderer(system, new Color(1f, 0.48f, 0.04f, 1f), true);
            system.Play();
            return system;
        }

        private Light CreateLight()
        {
            var lightObject = new GameObject("Fire Light");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            var lightComponent = lightObject.AddComponent<Light>();
            lightComponent.type = LightType.Point;
            lightComponent.shadows = LightShadows.Soft;
            lightComponent.intensity = 1f;
            lightComponent.range = 2f;
            lightComponent.color = new Color(1f, 0.36f, 0.05f);
            return lightComponent;
        }

        private ParticleSystem CreateParticleSystem(string objectName)
        {
            var particleObject = new GameObject(objectName);
            particleObject.transform.SetParent(transform, false);
            return particleObject.AddComponent<ParticleSystem>();
        }

        private void ConfigureRenderer(ParticleSystem system, Color tint, bool additive)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null)
                return;

            var material = new Material(shader)
            {
                name = "GSAR Runtime " + system.name,
                color = tint
            };

            if (additive)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 1f);
                material.renderQueue = 3000;
            }

            renderer.sharedMaterial = material;
            _runtimeMaterials.Add(material);
        }

        private static ParticleSystem.MinMaxGradient CreateGradient(Color start, Color middle, Color end)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(start, 0f),
                    new GradientColorKey(middle, 0.45f),
                    new GradientColorKey(end, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(start.a, 0f),
                    new GradientAlphaKey(middle.a, 0.55f),
                    new GradientAlphaKey(end.a, 1f)
                });
            return new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void PlayIfAssigned(ParticleSystem system)
        {
            if (system != null && !system.isPlaying)
                system.Play();
        }

        private static float Read(SimulationState state, string key)
        {
            double value;
            return state.Variables.TryGetValue(key, out value) ? (float)value : 0f;
        }

        private void OnDestroy()
        {
            foreach (var material in _runtimeMaterials)
            {
                if (material != null)
                    Destroy(material);
            }
            _runtimeMaterials.Clear();
        }
    }
}
