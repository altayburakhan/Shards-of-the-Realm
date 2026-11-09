using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Büyücünün ustalık görselleri (SHA-40): bir dalın 3. kademesi alınınca karakterde görünür, kodla çizilir. Kademe,
    /// yalnız 3. kademede gelen değerden anlaşılır: Kızıl Kor (BurnBlast) asanın ucunda kor; Bataklık Ruhu (PoisonPuddle)
    /// ayak altında yeşil kabarcıklı halka; Fırtına Kalbi (ChainGrowth) etrafta çakan kıvılcımlar; Yörünge (OrbitLaunch)
    /// dönen soluk rün halkası; Çatallanma / Sekme / Gecikme (ForkSplit, BounceEnemies, DelayLinkDamage) mermilerde rün izi.
    /// Geniş Çubuk / Simya parlaması ElementBar'da (BarMastery), Ayna Rünü MageEcho'da.
    /// </summary>
    public partial class MageCasting
    {
        public const float SparkSeconds = 0.45f;
        public const float SparkRadius = 0.7f;
        public const float SwampRadius = 0.55f;
        public const float RuneRingRadius = 0.85f;

        private static readonly Color EmberColor = new Color(1f, 0.55f, 0.15f);
        private static readonly Color SwampColor = new Color(0.45f, 0.9f, 0.3f);
        private static readonly Color RuneColor = new Color(0.7f, 0.55f, 1f);

        private SpriteRenderer ember;
        private SpriteRenderer swamp;
        private SpriteRenderer runeRing;
        private float nextSpark;
        private float nextBubble;
        private EquipmentRig rig;
        private static Sprite ringSprite;
        private static Sprite runeRingSprite;

        /// <summary>Geniş Çubuk ya da Simya ustalığı: element çubuğunun yuvaları parlar.</summary>
        public bool BarMastery => Stat(PlayerStat.FullBarDamage) > 0f || Stat(PlayerStat.TripleEcho) > 0f;

        /// <summary>Rün izi: Çatallanma, Sekme ya da Gecikme ustalığı.</summary>
        public bool RuneTrailMastery => Stat(PlayerStat.ForkSplit) > 0f || Stat(PlayerStat.BounceEnemies) > 0f ||
                                        Stat(PlayerStat.DelayLinkDamage) > 0f;

        private void MasteryTick()
        {
            if (!Application.isPlaying)
                return;
            var now = Time.time;
            UpdateEmber(Stat(PlayerStat.BurnBlast) > 0f, now);
            UpdateSwamp(Stat(PlayerStat.PoisonPuddle) > 0f, now);
            UpdateRuneRing(Stat(PlayerStat.OrbitLaunch) > 0f, now);
            if (Stat(PlayerStat.ChainGrowth) > 0f && now >= nextSpark)
            {
                nextSpark = now + SparkSeconds * Random.Range(0.6f, 1.4f);
                var center = (Vector2)transform.position + Vector2.up * 0.3f;
                var from = center + Random.insideUnitCircle.normalized * SparkRadius;
                var to = from + Random.insideUnitCircle * 0.35f;
                ShowBolt(from, to, 0.05f, MagicElement.Lightning);
            }
        }

        private SpriteRenderer Layer(string name, Sprite sprite, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            if (glowMaterial != null)
                renderer.sharedMaterial = glowMaterial;
            return renderer;
        }

        /// <summary>Kızıl Kor: asanın ucunda titreşen kor.</summary>
        private void UpdateEmber(bool on, float now)
        {
            if (!on)
            {
                if (ember != null)
                    ember.enabled = false;
                return;
            }
            if (rig == null)
                rig = GetComponent<EquipmentRig>();
            var staff = rig != null ? rig.Weapon : null;
            if (ember == null)
                ember = Layer("MasteryEmber", ElementSprite(MagicElement.Fire), sortingOrder + 2);
            ember.enabled = staff != null && staff.enabled && staff.gameObject.activeInHierarchy;
            if (!ember.enabled)
                return;
            var tip = staff.bounds.center + staff.transform.up * staff.bounds.extents.y;
            ember.transform.position = tip;
            ember.transform.localScale = Vector3.one * (0.75f + 0.2f * Mathf.Sin(now * 13f) + 0.1f * Mathf.Sin(now * 31f));
            ember.color = new Color(EmberColor.r, EmberColor.g, EmberColor.b, 0.85f);
        }

        /// <summary>Bataklık Ruhu: ayak altında nabız atan yeşil halka, arada yükselen kabarcıklar.</summary>
        private void UpdateSwamp(bool on, float now)
        {
            if (!on)
            {
                if (swamp != null)
                    swamp.enabled = false;
                return;
            }
            if (swamp == null)
            {
                swamp = Layer("MasterySwamp", RingSprite(), sortingOrder - 9);
                swamp.transform.localPosition = new Vector3(0f, -0.38f, 0f);
            }
            swamp.enabled = true;
            var pulse = 1f + 0.08f * Mathf.Sin(now * 3f);
            swamp.transform.localScale = new Vector3(SwampRadius * pulse, SwampRadius * 0.45f * pulse, 1f);
            swamp.color = new Color(SwampColor.r, SwampColor.g, SwampColor.b, 0.55f);
            if (now >= nextBubble)
            {
                nextBubble = now + Random.Range(0.25f, 0.6f);
                var at = (Vector2)swamp.transform.position + new Vector2(Random.Range(-SwampRadius, SwampRadius), Random.Range(-0.1f, 0.1f));
                Mote(at, Vector2.up * 0.35f, ElementSprite(MagicElement.Poison), 0.6f, 0.35f, 0.15f);
            }
        }

        /// <summary>Yörünge: karakterin çevresinde yavaş dönen soluk rün halkası (basık taşıyıcının içinde döner).</summary>
        private void UpdateRuneRing(bool on, float now)
        {
            if (!on)
            {
                if (runeRing != null)
                    runeRing.enabled = false;
                return;
            }
            if (runeRing == null)
            {
                var holder = new GameObject("MasteryRunes").transform;
                holder.SetParent(transform, false);
                holder.localPosition = new Vector3(0f, -0.1f, 0f);
                holder.localScale = new Vector3(RuneRingRadius, RuneRingRadius * 0.5f, 1f);
                runeRing = Layer("Ring", RuneRingSprite(), sortingOrder - 8, holder);
            }
            runeRing.enabled = true;
            runeRing.transform.localRotation = Quaternion.Euler(0f, 0f, now * 40f);
            runeRing.color = new Color(RuneColor.r, RuneColor.g, RuneColor.b, 0.3f + 0.1f * Mathf.Sin(now * 2f));
        }

        /// <summary>Rün izi: mermilerin arkasında kısa, mor rün kuyruğu (ustalık varsa).</summary>
        private void AddRuneTrail(Projectile bolt)
        {
            if (!Application.isPlaying || bolt == null || !RuneTrailMastery)
                return;
            var trail = bolt.gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.startWidth = 0.14f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.05f;
            trail.sortingOrder = sortingOrder - 1;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            trail.sharedMaterial = glowMaterial != null ? glowMaterial : shader != null ? new Material(shader) : null;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(RuneColor, 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
        }

        /// <summary>İnce halka (çapı 2 birim; ölçek = yarıçap).</summary>
        private static Sprite RingSprite()
        {
            if (ringSprite != null)
                return ringSprite;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var c = (size - 1) / 2f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / (size / 2f);
                var a = d > 1f ? 0f : d > 0.8f ? 1f : d > 0.6f ? 0.35f : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            texture.Apply();
            ringSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 2f);
            ringSprite.name = "MasteryRing";
            return ringSprite;
        }

        /// <summary>Üzerinde sekiz rün işareti olan halka.</summary>
        private static Sprite RuneRingSprite()
        {
            if (runeRingSprite != null)
                return runeRingSprite;
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var c = (size - 1) / 2f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = x - c;
                var dy = y - c;
                var d = Mathf.Sqrt(dx * dx + dy * dy) / (size / 2f);
                var angle = Mathf.Repeat(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, 45f);
                var rune = d > 0.78f && d < 0.98f && angle > 18f && angle < 27f;
                var a = rune ? 1f : d > 0.86f && d < 0.92f ? 0.6f : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            texture.Apply();
            runeRingSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 2f);
            runeRingSprite.name = "MasteryRuneRing";
            return runeRingSprite;
        }
    }
}
