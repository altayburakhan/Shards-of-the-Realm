using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Büyücü güçlendirmelerinin 3. seviye görselleri (SHA-260). Savaşçının MasteryVisuals'ı büyücüde kapalı olduğundan
    /// PlayerClassLoadout bu bileşeni çalışırken ekler ve kurulum değerlerini (malzeme, gövde, asa, ppu) oradan kopyalar.
    /// Her güçlendirmenin görseli ayrı bir parçada (MageMasteryVisuals.*.cs); hepsi küçük ve ölçülü.
    /// </summary>
    [RequireComponent(typeof(PlayerUpgrades))]
    public partial class MageMasteryVisuals : MonoBehaviour
    {
        [SerializeField] private Material glowMaterial;
        [SerializeField] private Material silhouetteMaterial;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer staff;
        [SerializeField] private float pixelsPerUnit = 52f;

        private PlayerUpgrades upgrades;
        private float time;

        private PlayerUpgrades Upgrades => upgrades != null ? upgrades : upgrades = GetComponent<PlayerUpgrades>();

        /// <summary>Gövdenin görünür ortası (karaktere göre, birim).</summary>
        private Vector3 Center => (body != null ? body.transform.localPosition : Vector3.zero) + new Vector3(0f, -0.05f, 0f);

        private int Order => body != null ? body.sortingOrder : 5;

        public void CopyFrom(MasteryVisuals source)
        {
            glowMaterial = source.GlowMaterial;
            silhouetteMaterial = source.SilhouetteMaterial;
            body = source.Body;
            staff = source.Weapon;
            pixelsPerUnit = source.PixelsPerUnit;
            Refresh();
        }

        public bool Has(MasteryVisual visual) => Upgrades != null && Upgrades.HasMastery(visual);

        /// <summary>Alınmış son seviyelere göre görselleri kurar ve açar/kapatır (yükseltme alınınca; testlerde elle).</summary>
        public void Refresh()
        {
            if (body == null)
                return;
            RefreshEmber();
            RefreshSwamp();
            RefreshStorm();
            RefreshDelay();
            RefreshAlchemy();
            RefreshOrbit();
            RefreshMirror();
            RefreshRicochet();
            RefreshFork();
            RefreshPips();
            Tick(0f);
        }

        /// <summary>Canlandırma (LateUpdate'ten; testlerde elle).</summary>
        public void Tick(float deltaTime)
        {
            time += deltaTime;
            if (body == null)
                return;
            TickEmber();
            TickSwamp();
            TickStorm(deltaTime);
            TickDelay();
            TickAlchemy();
            TickOrbit();
            TickMirror();
            TickRicochet();
            TickFork();
            TickPips();
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        /// <summary>Ayak hizasından yukarı süzülen parçacıklar (kor, kabarcık): ortak kurulum.</summary>
        private ParticleSystem CreateRising(string name, float feetPixels, float widthPixels, Vector2 lifetime, Vector2 speed,
            Vector2 sizePixels, Gradient colors, float perSecond, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Center + new Vector3(0f, feetPixels / pixelsPerUnit, 0f);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(sizePixels.x / pixelsPerUnit, sizePixels.y / pixelsPerUnit);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;

            var emission = system.emission;
            emission.rateOverTime = perSecond;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            // Kutu yerel +z'ye fırlatır; -90° X dönüşüyle yukarı. Yerel z ince: ayak hizasında bir çizgi.
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.scale = new Vector3(widthPixels / pixelsPerUnit, 0.01f, 0.05f);

            var overLife = system.colorOverLifetime;
            overLife.enabled = true;
            overLife.color = colors;

            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.15f;
            noise.frequency = 1.5f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (glowMaterial != null)
                renderer.sharedMaterial = glowMaterial;
            system.Play();
            return system;
        }

        private void OnUpgradeApplied(UpgradeDefinition upgrade) => Refresh();

        private void OnEnable()
        {
            if (Upgrades != null)
            {
                Upgrades.UpgradeApplied += OnUpgradeApplied;
                Upgrades.UpgradesCleared += Refresh;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (Upgrades != null)
            {
                Upgrades.UpgradeApplied -= OnUpgradeApplied;
                Upgrades.UpgradesCleared -= Refresh;
            }
        }

        private void LateUpdate() => Tick(Time.deltaTime);
    }
}
