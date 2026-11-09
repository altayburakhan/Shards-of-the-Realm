using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Rünbilimci (SHA-36): büyünün biçimini değiştiren yükseltmeler. Değerler PlayerStats'tan (yükseltmenin kademesi):
    /// Çatallanma (ek mermi/ışın, 3: isabette bölünür), Sekme (duvardan, 3: düşmandan da), Yörünge (sağ tık dönen küreler,
    /// 3: ışınlanınca fırlar), Gecikme (ağır mermi sonra patlar; 2-3: tuzak, aralarında yıldırım), Ayna Rünü (MageEcho).
    /// Hepsi birbiriyle ve elementlerle birleşir (ör. 3 çatal × 3 sekme × Fırtına zinciri).
    /// </summary>
    public partial class MageCasting
    {
        public const float ForkSpreadDegrees = 14f;
        public const float SplitSpreadDegrees = 35f;
        public const float SplitDamage = 0.5f;
        public const float BounceRetargetRange = 4f;
        public const float RuneBlastRadius = 1.3f;
        public const float MineDistance = 1.6f;
        public const float MineSpacing = 1.1f;
        public const int MaxRunes = 9;
        public const int MaxOrbs = 9;

        private PlayerUpgrades upgrades;

        /// <summary>Testler rün değerlerini doğrudan verebilir (null: PlayerUpgrades'in değerleri).</summary>
        public System.Func<PlayerStat, float> StatSource { get; set; }

        /// <summary>Yükseltmelerden gelen değer (yükseltme yoksa 0).</summary>
        public float Stat(PlayerStat stat)
        {
            if (StatSource != null)
                return StatSource(stat);
            if (upgrades == null)
                upgrades = GetComponent<PlayerUpgrades>();
            return upgrades != null && upgrades.Stats != null ? upgrades.Stats.Get(stat) : 0f;
        }

        private int StatInt(PlayerStat stat) => Mathf.Max(0, Mathf.RoundToInt(Stat(stat)));

        /// <summary>count yön: nişanın iki yanına ForkSpreadDegrees aralıkla açılır.</summary>
        public static IEnumerable<Vector2> ForkDirections(Vector2 aim, int count)
        {
            count = Mathf.Max(1, count);
            for (var i = 0; i < count; i++)
            {
                var angle = (i - (count - 1) / 2f) * ForkSpreadDegrees;
                yield return Quaternion.Euler(0f, 0f, angle) * aim;
            }
        }

        // ---- İleri mermiler (temel ok ve ağır mermi) ----

        /// <summary>İleri mermi atışı: çatal sayısı kadar mermi; Gecikme 2-3'te ağır mermi yerine tuzaklar.</summary>
        private void LaunchForward(ElementSpell? spell, bool heavy, Vector2 center, Vector2 origin, Vector2 aim, int damage,
            bool critical)
        {
            var forks = 1 + StatInt(PlayerStat.ForkCount);
            var mines = StatInt(PlayerStat.DelayMines);
            if (heavy && spell.HasValue && mines > 0)
            {
                PlaceMines(spell.Value, center, aim, damage, critical, Mathf.Max(mines, forks));
                return;
            }
            foreach (var direction in ForkDirections(aim, forks))
                LastBolt = LaunchBolt(spell, heavy, origin, direction, damage, critical, true);
        }

        /// <summary>Tek mermi: elementin etkileri ve rünler (sekme, bölünme, gecikme) giydirilir.</summary>
        private Projectile LaunchBolt(ElementSpell? spell, bool heavy, Vector2 position, Vector2 direction, int damage,
            bool critical, bool canSplit)
        {
            Projectile bolt;
            var delayed = heavy && spell.HasValue && Stat(PlayerStat.DelaySeconds) > 0f;
            if (!spell.HasValue)
            {
                bolt = SpawnBolt(position, direction, damage, critical, DamageType.Physical, boltKnockback, boltSpeed, boltRange,
                    1f, BoltSprite(), null);
            }
            else
            {
                var value = spell.Value;
                bolt = SpawnBolt(position, direction, damage, critical, value.Type, value.Knockback(boltKnockback),
                    boltSpeed * value.SpeedFactor, value.Range(boltRange), value.Scale, ElementSprite(value.Dominant),
                    value.Dominant);
                bolt.Pierces = value.Pierces && !delayed;
                // Kristal Odak: delmeyen ağır mermi birkaç düşman deler.
                if (heavy && !bolt.Pierces && !delayed)
                    bolt.PierceRemaining = Mathf.RoundToInt(GearEffect(Equipment.EquipmentEffect.FocusHeavyPierce));
                bolt.IgnoresArmor = value.IgnoresArmor;
                if (delayed)
                {
                    // Gecikme: değdiği yerde rün kalır, DelaySeconds sonra güçlü patlar.
                    bolt.Harmless = true;
                    bolt.Vanished += point => SpawnRune(value, point, damage, critical, false);
                }
                else
                {
                    var push = direction * value.Knockback(boltKnockback);
                    bolt.Struck += (target, _) =>
                    {
                        // Gök Gürültüsü: mermi de sersemletir.
                        if (value.StunSeconds > 0f && !target.IsDead && target.TryGetComponent(out Stagger stagger))
                            stagger.Apply(push, target.KnockbackSeconds, value.StunSeconds);
                        Affect(value, target);
                    };
                    // Magma: lav topu söndüğü yerde yanan zemin bırakır.
                    if (value.GroundSeconds > 0f)
                        bolt.Vanished += point => Ground(point, value);
                    // Obsidyen: soğuyan magma değdiği yerde duvar olur.
                    if (value.Has(MagicElement.Obsidian))
                        bolt.Vanished += point => ObsidianWall(point, bolt.Direction, value);
                }
            }
            ApplyBounce(bolt, spell);
            AddRuneTrail(bolt);
            if (canSplit && !delayed)
                ApplySplit(bolt, spell, heavy, damage, critical);
            return bolt;
        }

        /// <summary>Sekme: duvardan (3: düşmandan da) seker, her sekmede hasar artar.</summary>
        private void ApplyBounce(Projectile bolt, ElementSpell? spell)
        {
            var bounces = StatInt(PlayerStat.BounceCount);
            if (bounces <= 0)
                return;
            bolt.Bounces = bounces;
            bolt.BounceDamageBonus = Stat(PlayerStat.BounceDamage);
            MagicElement? element = spell.HasValue ? spell.Value.Dominant : (MagicElement?)null;
            bolt.Bounced += point => ShowImpact(point, element, 0.5f);
            if (Stat(PlayerStat.BounceEnemies) > 0f)
                bolt.Retarget = from => NextTarget(bolt, from);
        }

        /// <summary>Sekmenin sıradaki düşmanı: vurulandan BounceRetargetRange içinde, henüz vurulmamış en yakın düşman.</summary>
        private Vector2? NextTarget(Projectile bolt, Health from)
        {
            Vector2 at = from.transform.position;
            MeleeHitScanner.FindTargets(at, Vector2.zero, BounceRetargetRange, 360f, Faction.Enemy, runeTargets);
            Health best = null;
            var bestDistance = float.MaxValue;
            foreach (var target in runeTargets)
            {
                if (target == null || target == from || target.IsDead || bolt.HasHit(target))
                    continue;
                var distance = ((Vector2)target.transform.position - at).sqrMagnitude;
                if (distance < bestDistance && LineOfSight.IsClear(at, target.transform.position, target.transform))
                {
                    best = target;
                    bestDistance = distance;
                }
            }
            if (best == null)
                return null;
            return ((Vector2)best.transform.position - (Vector2)bolt.transform.position).normalized;
        }

        /// <summary>Çatallanma 3: ilk isabette mermi ForkSplit parçaya bölünür (parçalar ilk hedefe vurmaz, bölünmez).</summary>
        private void ApplySplit(Projectile bolt, ElementSpell? spell, bool heavy, int damage, bool critical)
        {
            var pieces = StatInt(PlayerStat.ForkSplit);
            if (pieces <= 0)
                return;
            var done = false;
            bolt.Struck += (target, _) =>
            {
                if (done || target == null)
                    return;
                done = true;
                Vector2 at = target.transform.position;
                var forward = bolt.Direction;
                var pieceDamage = Mathf.Max(1, Mathf.RoundToInt(damage * SplitDamage));
                for (var i = 0; i < pieces; i++)
                {
                    var angle = pieces == 1 ? 0f : Mathf.Lerp(-SplitSpreadDegrees, SplitSpreadDegrees, i / (pieces - 1f));
                    var piece = LaunchBolt(spell, heavy, at, Quaternion.Euler(0f, 0f, angle) * forward, pieceDamage, critical, false);
                    piece.Ignore(target);
                    piece.transform.localScale *= 0.7f;
                }
            };
        }

        // ---- Işın (çatal ve sekme) ----

        /// <summary>Işın: çatal sayısı kadar; her biri duvardan sekebilir (her sekmede hasar artar). Fırtına sonra zincirlenir.</summary>
        private void CastBeam(Vector2 origin, Vector2 aim, ElementSpell spell, int damage, bool critical, Vector2 from)
        {
            var width = SpellShape.BeamThickness(spell);
            var bounces = StatInt(PlayerStat.BounceCount);
            var bonus = Stat(PlayerStat.BounceDamage);
            var struck = new List<Health>();
            foreach (var direction in ForkDirections(aim, 1 + StatInt(PlayerStat.ForkCount)))
            {
                var start = origin;
                var dir = direction;
                var remaining = SpellShape.BeamReach(spell);
                var segmentDamage = damage;
                var left = bounces;
                var lineOfSightFrom = from;
                while (remaining > 0.05f)
                {
                    var length = WallHit(start, dir, remaining, out var normal);
                    var center = start + dir * (length / 2f);
                    var angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    MeleeHitScanner.FindTargetsInBox(center, new Vector2(length, width), angle, Faction.Enemy, hits);
                    hits.RemoveAll(h => struck.Contains(h));
                    Strike(spell, segmentDamage, critical, dir, false, lineOfSightFrom);
                    struck.AddRange(hits);
                    ShowBolt(start, start + dir * length, width, spell.Dominant);
                    if (normal == Vector2.zero || left <= 0)
                        break;
                    start += dir * length + normal * 0.05f;
                    lineOfSightFrom = start;
                    dir = Vector2.Reflect(dir, normal);
                    remaining -= length;
                    left--;
                    segmentDamage = Mathf.RoundToInt(segmentDamage * (1f + bonus));
                    ShowImpact(start, spell.Dominant, 0.5f);
                }
            }
            hits.Clear();
            hits.AddRange(struck);
            if (spell.ChainJumps > 0)
                Chain(spell, damage, critical);
        }

        /// <summary>Nişan yönünde ilk duvara uzaklık (en fazla max); duvar varsa yüzeyin normali, yoksa sıfır.</summary>
        private static float WallHit(Vector2 origin, Vector2 direction, float max, out Vector2 normal)
        {
            normal = Vector2.zero;
            var filter = new ContactFilter2D { useTriggers = false };
            var results = new RaycastHit2D[16];
            var count = Physics2D.Raycast(origin, direction, filter, results, max);
            var best = max;
            for (var i = 0; i < count; i++)
            {
                var collider = results[i].collider;
                if (collider == null || collider.GetComponentInParent<Health>() != null || !LineOfSight.Blocks(collider))
                    continue;
                if (results[i].distance < best)
                {
                    best = results[i].distance;
                    normal = results[i].normal;
                }
            }
            return best;
        }

        // ---- Gecikme: rün ve tuzaklar ----

        private readonly List<Health> runeTargets = new List<Health>();

        /// <summary>Gecikme 2-3: ağır mermi atılmaz, önüne count tuzak bırakılır (3'te üçgen, aralarında yıldırım).</summary>
        private void PlaceMines(ElementSpell spell, Vector2 center, Vector2 aim, int damage, bool critical, int count)
        {
            var side = new Vector2(-aim.y, aim.x);
            var placed = new List<MageRune>();
            for (var i = 0; i < count; i++)
            {
                var offset = (i - (count - 1) / 2f) * MineSpacing;
                var forward = MineDistance + (count == 3 && i == 1 ? 0.9f : 0f);
                var target = aim * forward + side * offset;
                var distance = target.magnitude;
                var direction = target / Mathf.Max(0.01f, distance);
                var free = WallHit(center, direction, distance + 0.3f, out _) - 0.3f;
                var rune = SpawnRune(spell, center + direction * Mathf.Clamp(free, 0.3f, distance), damage, critical, true);
                if (rune != null)
                    placed.Add(rune);
            }
            if (placed.Count > 1 && Stat(PlayerStat.DelayLinkDamage) > 0f)
                MageRune.Link(placed, Stat(PlayerStat.DelayLinkDamage));
            SfxPlayer.Play(SfxId.ScrollPickup, center);
        }

        private MageRune SpawnRune(ElementSpell spell, Vector2 at, int damage, bool critical, bool mine)
        {
            var boosted = Mathf.RoundToInt(damage * (1f + Stat(PlayerStat.DelayDamage)));
            var fuse = mine ? 0f : Mathf.Max(0.1f, Stat(PlayerStat.DelaySeconds));
            return MageRune.Spawn(this, spell, at, boosted, critical, fuse, mine, glowMaterial, sortingOrder);
        }

        /// <summary>Rünün patlaması: çevresindeki bütün düşmanlara büyünün vuruşu ve etkileri.</summary>
        internal void RuneBlast(ElementSpell spell, Vector2 center, int damage, bool critical)
        {
            MeleeHitScanner.FindTargets(center, Vector2.zero, RuneBlastRadius, 360f, Faction.Enemy, runeTargets);
            foreach (var target in runeTargets.ToArray())
            {
                if (target == null || target.IsDead || !LineOfSight.IsClear(center, target.transform.position, target.transform))
                    continue;
                var push = ((Vector2)target.transform.position - center).normalized;
                Hit(spell, target, damage, critical, push);
            }
            ShowRing(center, RuneBlastRadius, spell.Dominant);
            SfxPlayer.Play(CastSound(SpellForm.Ring, spell), center);
        }

        /// <summary>Tuzaklar arasındaki yıldırım çizgisinin vuruşu.</summary>
        internal void LinkStrike(Health target, int damage, Vector2 push) =>
            target.TakeDamage(new DamageInfo(damage, push, 0f, gameObject, false, DamageKind.Hit, false, DamageType.Lightning));

        internal void LinkVisual(Vector2 from, Vector2 to) => ShowBolt(from, to, 0.12f, MagicElement.Lightning);

        // ---- Yörünge ----

        /// <summary>Yörünge: çevrene atış etrafında OrbitSeconds dönen küreler olur (oyuncu atarsa onu, hayalet atarsa yerini döner).</summary>
        private bool TryOrbit(ElementSpell spell, int damage, bool critical, Vector2 center)
        {
            var orbs = StatInt(PlayerStat.OrbitOrbs);
            if (orbs <= 0)
                return false;
            var follow = (center - (Vector2)transform.position).sqrMagnitude < 0.01f ? transform : null;
            var seconds = Mathf.Max(0.5f, Stat(PlayerStat.OrbitSeconds));
            for (var i = 0; i < orbs; i++)
                MageOrb.Spawn(this, spell, damage, critical, follow, center, i * 360f / orbs, seconds, glowMaterial, sortingOrder);
            Spark(center, ElementIcon(spell.Dominant), 0.9f);
            return true;
        }

        internal void OrbStrike(ElementSpell spell, Health target, int damage, bool critical, Vector2 push) =>
            Hit(spell, target, damage, critical, push);

        /// <summary>Yörünge 3: ışınlanınca oyuncunun küreleri gidilen yöne mermi olarak fırlar.</summary>
        private void LaunchOrbs(Vector2 direction)
        {
            if (Stat(PlayerStat.OrbitLaunch) <= 0f || direction.sqrMagnitude < 0.0001f)
                return;
            foreach (var orb in MageOrb.Active.ToArray())
            {
                if (orb == null || orb.Owner != this || orb.Follow != transform)
                    continue;
                LaunchBolt(orb.Spell, true, orb.transform.position, direction.normalized, orb.Damage, orb.Critical, true);
                orb.Remove();
            }
        }

        // ---- Ayna Rünü 3 ----

        private int lastDamage;
        private bool lastCritical;

        /// <summary>Hayalet ölürken son büyüyü kat kat güçle kendi yerinden atar.</summary>
        private void OnGhostFaded(Vector2 at, float multiplier)
        {
            if (!LastForm.HasValue || multiplier <= 0f || lastDamage <= 0)
                return;
            var aim = Combat != null && Combat.Aim.sqrMagnitude > 0.0001f ? Combat.Aim.normalized : Vector2.down;
            var cursor = Input != null ? Input.CursorWorld : null;
            if (cursor.HasValue && (cursor.Value - at).sqrMagnitude > 0.04f)
                aim = (cursor.Value - at).normalized;
            Release(LastSpell, LastForm.Value, at, aim, Mathf.RoundToInt(lastDamage * multiplier), lastCritical);
            OnGhostSpawned(at);
        }
    }
}
