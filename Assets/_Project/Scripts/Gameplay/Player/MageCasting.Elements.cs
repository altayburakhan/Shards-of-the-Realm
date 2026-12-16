using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Elementçi (SHA-37): türetmeyi ve tepkimeleri derinleştiren yükseltmeler. Değerler PlayerStats'tan (kademe):
    /// Geniş Çubuk (çubuk 4-5 yuva, 3: dolu çubukla atış güçlü), Simya (üçlü türetme; türetilmiş ve üçlü elementler
    /// güçlü, 3: üçlü atış Yankı doldurur), Kızıl Kor (Yanık birikir, ölünce sıçrar, Yanık'la ölen patlar), Bataklık Ruhu
    /// (Zehirli izi uzun, zehirli düşman fazla hasar alır, ölünce zehir birikintisi), Fırtına Kalbi (zincir uzun, Yüklü izi
    /// bırakır, her sıçramada güçlenir).
    /// </summary>
    public partial class MageCasting
    {
        private void Update()
        {
            SyncBar();
            MasteryTick();
        }

        /// <summary>Çubuğun yuva sayısını ve üçlü türetmeyi yükseltmelere göre ayarlar.</summary>
        public void SyncBar()
        {
            // Kadim Asa çubuğa yuva ekler, Kadim Tomar üçlü türetmeyi açar (SHA-113).
            queue.Capacity = ElementQueue.DefaultCapacity + StatInt(PlayerStat.BarCapacity) +
                             Mathf.RoundToInt(GearEffect(ShardsOfTheRealm.Gameplay.Equipment.EquipmentEffect.StaffBarSlots));
            queue.AllowTriples = Stat(PlayerStat.TripleDerive) > 0f || GearEffect(ShardsOfTheRealm.Gameplay.Equipment.EquipmentEffect.FocusTripleDerive) > 0f;
        }

        /// <summary>Büyünün hasarı: Simya'nın türetilmiş / üçlü bonuslarıyla.</summary>
        public int SpellDamage(ElementSpell spell, float power) =>
            Mathf.RoundToInt(spell.Damage(power, Stat(PlayerStat.DerivedDamageBonus), Stat(PlayerStat.TripleDamageBonus)) *
                             ElementPowerFactor * StaffMultiplier(spell) * (spell.Count >= 3 ? 1f + TripleCastBonus : 1f) *
                             SpellDamageScale);

        /// <summary>
        /// Büyü ve tepkime hasarının genel çarpanı (SHA-251): güçlendirmesiz üçlü büyü 21 vuruyordu, fazlaydı.
        /// </summary>
        public const float SpellDamageScale = 0.75f;

        // Kızıl Kor ve Bataklık Ruhu değerleri.
        public const float BurnSpreadRange = 3f;
        public const float BurnBlastRadius = 1.3f;
        public const float PuddleRadius = 1.1f;
        public const float PuddleSeconds = 4f;

        /// <summary>Kızıl Kor: Yanık en fazla bu kadar birikir (yükseltme yoksa 1: birikmez).</summary>
        public int BurnStackLimit => Mathf.Max(1, StatInt(PlayerStat.BurnStacks));

        /// <summary>Bırakılan izin süresi: Bataklık Ruhu'yla Zehirli izi uzun sürer.</summary>
        public float MarkSecondsFor(MagicElement element)
        {
            var poisonSeconds = Stat(PlayerStat.PoisonMarkSeconds);
            return ElementMarks.MarkOf(element) == MagicElement.Poison && poisonSeconds > 0f
                ? poisonSeconds : ElementMarks.MarkSeconds;
        }

        /// <summary>Düşman zehirli mi (zehir sürüyor ya da Zehirli izi var)?</summary>
        public static bool IsPoisoned(Health target) =>
            target != null && ((target.TryGetComponent(out Poison poison) && poison.IsPoisoned) ||
                               ElementMarks.HasMark(target, MagicElement.Poison));

        /// <summary>Bataklık Ruhu 2: zehirli düşmana büyü hasarı artar.</summary>
        public int PoisonScaled(Health target, int damage)
        {
            var bonus = Stat(PlayerStat.PoisonVulnerability);
            return bonus > 0f && IsPoisoned(target) ? Mathf.RoundToInt(damage * (1f + bonus)) : damage;
        }

        private readonly List<Health> deathTargets = new List<Health>();

        /// <summary>
        /// Bir düşman öldü: Kızıl Kor 2'de yanıyorsa Yanık en yakın düşmana sıçrar, 3'te Yanık'la öldüyse çevresine
        /// patlar; Bataklık Ruhu 3'te zehirliyse yerinde zehir birikintisi kalır. Yalnız oyuncunun yaktığı/zehirlediği.
        /// </summary>
        private void OnAnyDamaged(Health target, DamageInfo hit, int dealt)
        {
            if (target == null || !target.IsDead || target.Faction != Faction.Enemy || dealt <= 0 || !isActiveAndEnabled)
                return;
            Vector2 at = target.transform.position;
            var burn = target.TryGetComponent(out Burn b) && b.Source == gameObject ? b : null;
            var burnedToDeath = hit.Kind == DamageKind.Burn && hit.Source == gameObject;
            var burning = burn != null && (burn.IsBurning || burnedToDeath);
            if (burning && Stat(PlayerStat.BurnSpread) > 0f)
                SpreadBurn(target, at, Mathf.Max(1, burn.DamagePerTick), burn.Stacks);
            if (burnedToDeath && Stat(PlayerStat.BurnBlast) > 0f)
                BurnBlast(at, target);
            if (Stat(PlayerStat.PoisonPuddle) > 0f && WasPoisonedByMe(target))
                PoisonPuddle(at);
            if (RotCarrier.IsCarrying(target, gameObject))
                SpreadRot(target, at);
        }

        // ---- Simya: üçlü türetmeler ----

        public const float RotSpreadRadius = 1.8f;
        public const float ObsidianWallLength = 2.4f;
        public const float ObsidianWallThickness = 0.45f;
        public const float StormCloudStrikeSeconds = 1f;
        public const float StormCloudForward = 3.5f;

        /// <summary>Atıştan sonra üçlülerin kalıcı etkisi: Yıldırım Bulutu (ileri atışta önde, çevrene atışta oyuncunun yerinde).</summary>
        private void ReleaseTriples(ElementSpell spell, SpellForm form, Vector2 center, Vector2 aim)
        {
            if (!spell.Has(MagicElement.StormCloud))
                return;
            var at = center;
            if (form != SpellForm.Ring)
            {
                var reach = Mathf.Min(StormCloudForward, form == SpellForm.Beam ? SpellShape.BeamReach(spell) : StormCloudForward);
                at = center + aim * (WallHit(center, aim, reach, out _) * 0.9f);
            }
            StormCloud(at, spell.StormCloudRadius);
        }

        /// <summary>Yıldırım Bulutu: içindeki her düşmanı saniyede bir yıldırımla çarpar (tepkime kadar hasar).</summary>
        private void StormCloud(Vector2 at, float radius)
        {
            var source = gameObject;
            var damage = ReactionDamage;
            var lastStrike = new Dictionary<Health, float>();
            DressZone(MageZone.Spawn(at, radius, ElementSpell.StormCloudSeconds, ElementColor(MagicElement.StormCloud),
                glowMaterial, sortingOrder, t =>
                {
                    var now = Time.time;
                    if (lastStrike.TryGetValue(t, out var last) && now - last < StormCloudStrikeSeconds - 0.05f)
                        return;
                    lastStrike[t] = now;
                    t.TakeDamage(new DamageInfo(PoisonScaled(t, damage), Vector2.zero, 0f, source, false, DamageKind.Hit, false,
                        DamageType.Lightning));
                    if (Application.isPlaying)
                    {
                        Vector2 to = t.transform.position;
                        ShowCloudStrike(to);
                    }
                }), MagicElement.Steam);
            SfxPlayer.Play(SfxId.LightningChain, at);
        }

        /// <summary>Obsidyen: değdiği yerde uçuş yönüne dik, ObsidianWallSeconds duran bir duvar yükselir (oyuncunun dibinde değil).</summary>
        private void ObsidianWall(Vector2 at, Vector2 direction, ElementSpell spell)
        {
            if (((Vector2)transform.position - at).sqrMagnitude < 1.2f * 1.2f)
                return;
            ObsidianWallPiece.Spawn(at, direction, ObsidianWallLength, ObsidianWallThickness, ElementSpell.ObsidianWallSeconds,
                ElementColor(MagicElement.Obsidian), sortingOrder);
            ShowImpact(at, MagicElement.Earth, 1f);
            SfxPlayer.Play(SfxId.DwarfSlam, at);
        }

        /// <summary>Çürük Alev'le vurulan düşman ölünce çevresindekilere yanık ve zehir bulaşır.</summary>
        private void SpreadRot(Health dead, Vector2 at)
        {
            MeleeHitScanner.FindTargets(at, Vector2.zero, RotSpreadRadius, 360f, Faction.Enemy, deathTargets);
            var spell = new ElementSpell(new[] { MagicElement.RotFlame });
            foreach (var other in deathTargets.ToArray())
            {
                if (other == null || other == dead || other.IsDead || !LineOfSight.IsClear(at, other.transform.position, other.transform))
                    continue;
                ApplyEffects(spell, other, gameObject, BurnStackLimit, 1f, ElementPowerFactor);
                RotCarrier.Mark(other, gameObject);
                ShowBolt(at, other.transform.position, 0.12f, MagicElement.RotFlame);
            }
            ShowImpact(at, MagicElement.Poison, 0.9f);
        }

        private bool WasPoisonedByMe(Health target) =>
            (target.TryGetComponent(out Poison poison) && poison.IsPoisoned && poison.Source == gameObject) ||
            ElementMarks.HasMark(target, MagicElement.Poison);

        /// <summary>Yanık en yakın (görüş hattındaki) düşmana sıçrar; birikmiş katları da taşır.</summary>
        private void SpreadBurn(Health dead, Vector2 at, int damagePerSecond, int stacks)
        {
            MeleeHitScanner.FindTargets(at, Vector2.zero, BurnSpreadRange, 360f, Faction.Enemy, deathTargets);
            Health best = null;
            var bestDistance = float.MaxValue;
            foreach (var other in deathTargets)
            {
                if (other == null || other == dead || other.IsDead)
                    continue;
                var distance = ((Vector2)other.transform.position - at).sqrMagnitude;
                if (distance < bestDistance && LineOfSight.IsClear(at, other.transform.position, other.transform))
                {
                    best = other;
                    bestDistance = distance;
                }
            }
            if (best == null)
                return;
            var perStack = Mathf.Max(1, damagePerSecond / Mathf.Max(1, stacks));
            for (var i = 0; i < Mathf.Max(1, stacks); i++)
                Burn.IgniteStacking(best, ElementSpell.BurnBaseSeconds + 1f, perStack, gameObject, BurnStackLimit);
            Vector2 to = best.transform.position;
            ShowBolt(at, to, 0.15f, MagicElement.Fire);
            ShowImpact(to, MagicElement.Fire, 0.6f);
        }

        /// <summary>Yanık'la ölen düşmanın küçük patlaması: çevresindekilere tepkime kadar ateş hasarı ve yanık.</summary>
        private void BurnBlast(Vector2 at, Health dead)
        {
            var damage = ReactionDamage;
            MeleeHitScanner.FindTargets(at, Vector2.zero, BurnBlastRadius, 360f, Faction.Enemy, deathTargets);
            foreach (var other in deathTargets.ToArray())
            {
                if (other == null || other == dead || other.IsDead || !LineOfSight.IsClear(at, other.transform.position, other.transform))
                    continue;
                var away = ((Vector2)other.transform.position - at).normalized;
                other.TakeDamage(new DamageInfo(damage, away, 2f, gameObject, false, DamageKind.Hit, false, DamageType.Fire));
                Burn.IgniteStacking(other, ElementSpell.BurnBaseSeconds, ElementSpell.BurnDamagePerFire, gameObject, BurnStackLimit);
            }
            ShowRing(at, BurnBlastRadius, MagicElement.Fire);
            SfxPlayer.Play(SfxId.EmberBurst, at);
        }

        /// <summary>Zehir birikintisi: içindekiler zehirlenir ve iyileşemez.</summary>
        private void PoisonPuddle(Vector2 at)
        {
            var source = gameObject;
            DressZone(MageZone.Spawn(at, PuddleRadius, PuddleSeconds, ElementColor(MagicElement.Poison), glowMaterial,
                sortingOrder, t =>
                {
                    var poison = t.TryGetComponent(out Poison existing) ? existing : t.gameObject.AddComponent<Poison>();
                    poison.Extend(1f, ElementSpell.PoisonDamagePerPoison, 1f, source);
                    t.BlockHealing(1f);
                }), MagicElement.Poison);
            SfxPlayer.Play(SfxId.VineLash, at);
        }

        /// <summary>Atış anı: Simya 3'te üçlü element içeren atış Yankı doldurur.</summary>
        private void OnElementalistCast(ElementSpell spell)
        {
            if (Stat(PlayerStat.TripleEcho) <= 0f || !spell.HasTriple)
                return;
            Echo?.Add(MageEcho.PerCombine);
        }
    }

    /// <summary>Çürük Alev'in taşıyıcısı: vurulan düşman bir süre işaretli kalır, bu sürede ölürse çürük bulaşır.</summary>
    public class RotCarrier : MonoBehaviour
    {
        public const float Seconds = 6f;
        private float until;
        private GameObject owner;

        public static void Mark(Health target, GameObject from)
        {
            if (target == null || target.IsDead)
                return;
            var carrier = target.TryGetComponent(out RotCarrier existing) ? existing : target.gameObject.AddComponent<RotCarrier>();
            carrier.until = Time.time + Seconds;
            carrier.owner = from;
        }

        public static bool IsCarrying(Health target, GameObject from) =>
            target != null && target.TryGetComponent(out RotCarrier carrier) && carrier.owner == from && Time.time < carrier.until;
    }

    /// <summary>Obsidyen duvarı: kodla çizilen koyu taş blok; süre bitince söner ve kalkar. Yolu ve görüşü keser.</summary>
    public class ObsidianWallPiece : MonoBehaviour
    {
        private float seconds;
        private float age;
        private SpriteRenderer spriteRenderer;
        private static Sprite block;

        public static ObsidianWallPiece Spawn(Vector2 at, Vector2 direction, float length, float thickness, float seconds,
            Color color, int sortingOrder)
        {
            var go = new GameObject("ObsidianWall");
            go.transform.position = at;
            var dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            // Uçuş yönüne dik.
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f);
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(length, thickness);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Block();
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = new Vector2(length, thickness);
            renderer.color = Color.Lerp(Color.white, color, 0.25f);
            renderer.sortingOrder = sortingOrder - 1;
            var wall = go.AddComponent<ObsidianWallPiece>();
            wall.seconds = Mathf.Max(0.5f, seconds);
            wall.spriteRenderer = renderer;
            return wall;
        }

        private void Update()
        {
            age += Time.deltaTime;
            var t = age / seconds;
            if (spriteRenderer != null)
            {
                var c = spriteRenderer.color;
                c.a = t < 0.85f ? 1f : Mathf.Clamp01(1f - (t - 0.85f) / 0.15f);
                spriteRenderer.color = c;
            }
            if (age >= seconds)
                Destroy(gameObject);
        }

        /// <summary>Kenarı açık, içi koyu taş (8 px, dilimlenir).</summary>
        private static Sprite Block()
        {
            if (block != null)
                return block;
            const int size = 8;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var edge = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                var shine = (x + y) % 5 == 0 && !edge;
                texture.SetPixel(x, y, edge ? new Color(0.8f, 0.75f, 0.95f) : shine ? new Color(0.55f, 0.5f, 0.7f) : new Color(0.3f, 0.26f, 0.38f));
            }
            texture.Apply();
            block = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect,
                new Vector4(2, 2, 2, 2));
            block.name = "ObsidianBlock";
            return block;
        }
    }
}
