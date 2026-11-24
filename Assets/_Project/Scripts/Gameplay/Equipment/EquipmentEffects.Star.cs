using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Yıldız takımı: Yıldız Kılıcı'yla her saldırı bir Yıldız Enerjisi verir; enerji dolunca sonraki saldırı yıldız patlaması
    /// olur: vurduğu ilk düşmana ek hasar, yakındakilere yarısı. Mordan itibaren Z ile imlecin olduğu yere yıldız düşer.
    /// Yıldız Kalkanı'yla düşman öldürmek süreli geçici kalkan puanı verir (en fazla belli bir puan). Takımda her yıldız
    /// patlaması da geçici kalkan puanı verir.
    /// </summary>
    public partial class EquipmentEffects
    {
        public const float StarBurstRadius = 2f;
        public const float StarFallRadius = 1.5f;
        /// <summary>Yıldızın düşebileceği en uzak yer (birim; imleç daha uzaktaysa o yönde buraya düşer).</summary>
        public const float StarFallReach = 7f;
        public const float StarFallCooldown = 8f;
        public const float StarBurstFps = 11f;
        public const float StarFallFps = 16f;
        /// <summary>Yıldız yere bu kadar sn sonra iner (efektin 4. karesi); hasar o an verilir.</summary>
        public const float StarFallDelay = 0.2f;
        /// <summary>Yıldız düşüşünün yere değdiği yer (çapa ortada; düşüş yukarıdan gelir).</summary>
        public static readonly Vector2 StarFeetOffset = new Vector2(0f, -0.3f);

        [Tooltip("Yıldız patlamasının kareleri (çapa ortada).")]
        [SerializeField] private Sprite[] starBurstFrames = new Sprite[0];
        [Tooltip("Yıldız düşüşünün kareleri (çapa ortada: yere değdiği yer).")]
        [SerializeField] private Sprite[] starFallFrames = new Sprite[0];

        private int starEnergy;
        private bool starCharged;
        private int starChargedSwing = -1;
        private readonly System.Collections.Generic.List<(Vector2 at, float when, int damage)> fallingStars =
            new System.Collections.Generic.List<(Vector2 at, float when, int damage)>();

        /// <summary>Yıldız patlamasının görüntüsü ve sesi (Yıldız Dokuma Çizme'nin kayan yıldızı da kullanır).</summary>
        public void PlayStarBurst(Vector2 at)
        {
            SfxPlayer.Play(SfxId.StarBurst, at);
            if (starBurstFrames.Length > 0)
                EffectFlipbook.Play(starBurstFrames, at, 0f, StarBurstFps, EffectMaterial, EquipmentVfx.SortingOrder);
        }

        public Sprite[] StarBurstFrames => starBurstFrames;
        public Sprite[] StarFallFrames => starFallFrames;

        public int StarEnergy => starEnergy;
        public bool IsStarCharged => starCharged;
        public int StarEnergyMax => Mathf.Max(1, Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.StarEnergyMax)));

        public void SetStarFrames(Sprite[] burst, Sprite[] fall)
        {
            starBurstFrames = burst ?? new Sprite[0];
            starFallFrames = fall ?? new Sprite[0];
        }

        /// <summary>Yeni savurma: enerji doluysa bu savurma patlar (enerji sıfırlanır), değilse enerji birikir.</summary>
        private void StarOnAttack()
        {
            if (Equipment.Effect(EquipmentEffect.StarBurstDamage) <= 0f)
            {
                starEnergy = 0;
                starCharged = false;
                return;
            }
            if (starEnergy >= StarEnergyMax)
            {
                starEnergy = 0;
                starCharged = true;
                starChargedSwing = swingCount;
            }
            else
            {
                starEnergy++;
                starCharged = false;
            }
        }

        private void StarOnHit(Health target)
        {
            if (!starCharged || starChargedSwing != swingCount)
                return;
            starCharged = false;
            StarBurst(target);
        }

        /// <summary>Yıldız patlaması: hedefe ek hasar, yakındakilere yarısı; takımda geçici kalkan puanı. Vurulan sayısı.</summary>
        public int StarBurst(Health target)
        {
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.StarBurstDamage));
            if (target == null || damage <= 0)
                return 0;
            var at = (Vector2)target.transform.position;
            var hits = 0;
            if (!target.IsDead)
            {
                target.TakeDamageOverTime(damage, gameObject);
                hits++;
            }
            MeleeHitScanner.FindTargets(at, Vector2.right, StarBurstRadius, 360f, Faction.Enemy, targets);
            foreach (var other in targets.ToArray())
            {
                if (other == target)
                    continue;
                other.TakeDamageOverTime(Mathf.Max(1, damage / 2), gameObject);
                hits++;
            }
            AddShieldPoints(Mathf.RoundToInt(Equipment.SetEffect(EquipmentEffect.SetShieldPerStarBurst)), ShieldPointSeconds,
                ShieldPointCapNow);
            SfxPlayer.Play(SfxId.StarBurst, at);
            if (starBurstFrames.Length > 0)
                EffectFlipbook.Play(starBurstFrames, at, 0f, StarBurstFps, EffectMaterial, EquipmentVfx.SortingOrder);
            return hits;
        }

        /// <summary>Geçici kalkan puanlarının şu anki üst sınırı (kalkanınki ya da takımınki; 0 = sınırsız).</summary>
        private int ShieldPointCapNow => Mathf.RoundToInt(Mathf.Max(Equipment.Effect(EquipmentEffect.ShieldPointCap),
            Equipment.SetEffect(EquipmentEffect.SetShieldPointCap)));

        /// <summary>Yıldızın düşeceği yer: imleç (en fazla StarFallReach uzakta), yoksa nişan yönünde.</summary>
        public Vector2 StarFallTarget(Vector2 aim)
        {
            var origin = (Vector2)transform.position;
            Vector2? cursor = TryGetComponent(out PlayerInputReader reader) ? reader.CursorWorld : null;
            var to = cursor.HasValue ? cursor.Value - origin : (aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down) * 4f;
            return origin + Vector2.ClampMagnitude(to, StarFallReach);
        }

        /// <summary>Yıldız düşüşü (Z): yıldız düşmeye başlar; StarFallDelay sonra at çevresindeki düşmanlar hasar alır.</summary>
        public bool StarFall(Vector2 at)
        {
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.StarFallDamage));
            if (damage <= 0)
                return false;
            fallingStars.Add((at, Time.time + StarFallDelay, damage));
            SfxPlayer.Play(SfxId.StarFall, at);
            if (starFallFrames.Length > 0)
                EffectFlipbook.Play(starFallFrames, at + StarFeetOffset, 0f, StarFallFps, EffectMaterial,
                    EquipmentVfx.SortingOrder);
            return true;
        }

        /// <summary>Yere inme zamanı gelen yıldızlar vurur (Update'ten). Vurulan düşman sayısını döner.</summary>
        public int LandFallingStars(bool now = false)
        {
            var hits = 0;
            for (var i = fallingStars.Count - 1; i >= 0; i--)
            {
                var (at, when, damage) = fallingStars[i];
                if (!now && Time.time < when)
                    continue;
                fallingStars.RemoveAt(i);
                MeleeHitScanner.FindTargets(at, Vector2.right, StarFallRadius, 360f, Faction.Enemy, targets);
                foreach (var target in targets.ToArray())
                {
                    target.TakeDamage(new DamageInfo(damage, (Vector2)target.transform.position - at, 3f, gameObject));
                    hits++;
                }
            }
            return hits;
        }

        /// <summary>Kılıç bir düşmanı öldürdü: Yıldız Kalkanı geçici kalkan puanı verir.</summary>
        public void StarOnKill(Health target) =>
            AddShieldPoints(Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.KillShieldPoints)),
                Equipment.Effect(EquipmentEffect.KillShieldSeconds), ShieldPointCapNow);
    }
}
