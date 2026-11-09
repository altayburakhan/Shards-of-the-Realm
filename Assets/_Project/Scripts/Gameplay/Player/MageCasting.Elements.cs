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
        private void Update() => SyncBar();

        /// <summary>Çubuğun yuva sayısını ve üçlü türetmeyi yükseltmelere göre ayarlar.</summary>
        public void SyncBar()
        {
            queue.Capacity = ElementQueue.DefaultCapacity + StatInt(PlayerStat.BarCapacity);
            queue.AllowTriples = Stat(PlayerStat.TripleDerive) > 0f;
        }

        /// <summary>Büyünün hasarı: Simya'nın türetilmiş / üçlü bonuslarıyla.</summary>
        public int SpellDamage(ElementSpell spell, float power) =>
            spell.Damage(power, Stat(PlayerStat.DerivedDamageBonus), Stat(PlayerStat.TripleDamageBonus));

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
}
