using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Kemik takımı: Kemik Kılıcı Z ile iskelet yoldaşlar çağırır (yeşil normal, mavi okçu, mor okçu + normal, turuncu
    /// üçüne dev de eklenir); ölene kadar kalırlar, Z yalnızca ölmüş olanları yeniden çağırır. Can ve hasarları oyuncunun o
    /// anki hasarına göredir. Kemik Kalkanı'yla öldürülen düşmanlar olasılıkla ufak iskelete döner (can ve hasar bölüm
    /// numarasına göre) ve yoldaşların saldırı hızı artar. Takımda yoldaşların saldırı hızı daha çok, turuncuda canı da artar.
    /// Yoldaşlar düşman iskelet, okçu iskelet ve dev iskeletin kendileridir; yoldaş tonuyla boyanırlar. Ufak iskelet küçültülmüş
    /// iskelettir.
    /// </summary>
    public partial class EquipmentEffects
    {
        public enum CompanionKind
        {
            Skeleton,
            Archer,
            Giant,
            Small,
        }

        public const float SummonCooldown = 12f;

        public static string CompanionName(CompanionKind kind) => kind switch
        {
            CompanionKind.Archer => Core.Localization.Loc.Get("companion.archer"),
            CompanionKind.Giant => Core.Localization.Loc.Get("companion.giant"),
            CompanionKind.Small => Core.Localization.Loc.Get("companion.small"),
            _ => Core.Localization.Loc.Get("companion.skeleton"),
        };
        public const float SmallScale = 0.7f;
        public const int MaxSmallSkeletons = 4;
        /// <summary>Yoldaşların canı ve hasarı: oyuncunun kılıç hasarının katı (ufak iskelet: bölüm numarasının katı).</summary>
        public const float SkeletonHealth = 2f;
        public const float SkeletonDamage = 0.5f;
        public const float ArcherHealth = 1f;
        public const float ArcherDamage = 0.5f;
        public const float GiantHealth = 3f;
        public const float GiantDamage = 1f;
        public const float SmallHealthPerRoom = 4f;
        public const float SmallDamagePerRoom = 2f;
        public const float SummonFps = 12f;
        /// <summary>Yoldaş iskeletlerin tonu: düşman iskeletlerinden ayrılsınlar diye soluk yeşil-mavi.</summary>
        public static readonly Color CompanionTint = new Color(0.5f, 1f, 0.75f);

        /// <summary>Ufak iskeletin can ve hasarı bölüm numarasına göre (DungeonRun her bölümde ayarlar; Sandbox'ta 1).</summary>
        public static int RoomNumber = 1;

        [Tooltip("Yoldaş iskeletler: düşman iskelet, okçu iskelet ve dev iskelet prefab'ları.")]
        [SerializeField] private GameObject skeletonPrefab;
        [SerializeField] private GameObject archerPrefab;
        [SerializeField] private GameObject giantPrefab;
        [Tooltip("İskelet çağrılınca yerden yükselen efektin kareleri (çapa ortada: ayaklar).")]
        [SerializeField] private Sprite[] summonFrames = new Sprite[0];

        private readonly Dictionary<CompanionKind, EnemyController> summoned = new Dictionary<CompanionKind, EnemyController>();
        private readonly List<EnemyController> smallSkeletons = new List<EnemyController>();

        public GameObject SkeletonPrefab => skeletonPrefab;
        public GameObject ArcherPrefab => archerPrefab;
        public GameObject GiantPrefab => giantPrefab;
        public Sprite[] SummonFrames => summonFrames;

        public void SetBoneCompanions(GameObject skeleton, GameObject archer, GameObject giant, Sprite[] summon)
        {
            skeletonPrefab = skeleton;
            archerPrefab = archer;
            giantPrefab = giant;
            summonFrames = summon ?? new Sprite[0];
        }

        /// <summary>Yaşayan yoldaş (çağrılan türden), yoksa null.</summary>
        public EnemyController Companion(CompanionKind kind) =>
            summoned.TryGetValue(kind, out var ally) && IsAlive(ally) ? ally : null;

        public int SmallSkeletonCount
        {
            get
            {
                smallSkeletons.RemoveAll(s => !IsAlive(s));
                return smallSkeletons.Count;
            }
        }

        private static bool IsAlive(EnemyController ally) =>
            ally != null && ally.TryGetComponent(out Health health) && !health.IsDead;

        /// <summary>Yoldaşların saldırı hızı çarpanı: kalkanınki ya da takımınki (büyüğü).</summary>
        public float CompanionSpeedMultiplier => 1f + Mathf.Max(Equipment.Effect(EquipmentEffect.CompanionAttackSpeed),
            Equipment.SetEffect(EquipmentEffect.SetCompanionAttackSpeed));

        private float CompanionHealthMultiplier => 1f + Equipment.SetEffect(EquipmentEffect.SetCompanionHealth);

        private float PlayerDamage => Combat != null ? Combat.AttackDamage : 10f;

        /// <summary>Kılıcın çağırdığı türler (tiere göre).</summary>
        public IEnumerable<CompanionKind> SummonKinds()
        {
            if (Equipment.Effect(EquipmentEffect.SummonSkeleton) > 0f)
                yield return CompanionKind.Skeleton;
            if (Equipment.Effect(EquipmentEffect.SummonArcher) > 0f)
                yield return CompanionKind.Archer;
            if (Equipment.Effect(EquipmentEffect.SummonGiant) > 0f)
                yield return CompanionKind.Giant;
        }

        /// <summary>İskeletleri çağır (Z): ölmüş ya da hiç çağrılmamış türler çağrılır. Çağrılan sayısını döner.</summary>
        public int SummonSkeletons()
        {
            var count = 0;
            var index = 0;
            foreach (var kind in SummonKinds())
            {
                index++;
                if (Companion(kind) != null)
                    continue;
                var angle = index * 2.1f;
                var at = (Vector2)transform.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.1f;
                var ally = SpawnCompanion(kind, at);
                if (ally == null)
                    continue;
                summoned[kind] = ally;
                count++;
            }
            if (count > 0)
                SfxPlayer.Play(SfxId.SkeletonSummon, transform.position);
            return count;
        }

        /// <summary>Bir yoldaş iskelet yaratır (türüne göre can, hasar, boyut, atış).</summary>
        public EnemyController SpawnCompanion(CompanionKind kind, Vector2 at)
        {
            var prefab = kind switch
            {
                CompanionKind.Archer => archerPrefab,
                CompanionKind.Giant => giantPrefab,
                _ => skeletonPrefab,
            };
            if (prefab == null)
                return null;
            var instance = Instantiate(prefab, at, Quaternion.identity);
            instance.name = "Companion" + kind;
            var ally = instance.GetComponent<EnemyController>();
            if (ally == null)
            {
                Destroy(instance);
                return null;
            }
            float health, damage;
            switch (kind)
            {
                case CompanionKind.Archer:
                    health = PlayerDamage * ArcherHealth;
                    damage = PlayerDamage * ArcherDamage;
                    break;
                case CompanionKind.Giant:
                    health = PlayerDamage * GiantHealth;
                    damage = PlayerDamage * GiantDamage;
                    break;
                case CompanionKind.Small:
                    health = Mathf.Max(1, RoomNumber) * SmallHealthPerRoom;
                    damage = Mathf.Max(1, RoomNumber) * SmallDamagePerRoom;
                    instance.transform.localScale = Vector3.one * SmallScale;
                    break;
                default:
                    health = PlayerDamage * SkeletonHealth;
                    damage = PlayerDamage * SkeletonDamage;
                    break;
            }
            ally.MakeAlly(transform, Mathf.RoundToInt(health * CompanionHealthMultiplier), Mathf.Max(1, Mathf.RoundToInt(damage)),
                CompanionSpeedMultiplier, CompanionTint);
            if (summonFrames.Length > 0)
                EffectFlipbook.Play(summonFrames, at + SummonFeetOffset, 0f, SummonFps, EffectMaterial, EquipmentVfx.SortingOrder);
            return ally;
        }

        /// <summary>Çağırma efektinin yere değdiği yer: iskeletin ayakları (merkezine göre, birim).</summary>
        public static readonly Vector2 SummonFeetOffset = new Vector2(0f, -0.35f);

        /// <summary>Kemik Kalkanı: ölen düşman olasılıkla ufak iskelete döner (Health.AnyDamaged).</summary>
        private void BoneOnAnyDamage(Health target, DamageInfo hit, int dealt)
        {
            if (target == null || !target.IsDead || dealt <= 0 || target.Faction != Faction.Enemy)
                return;
            SpreadRot(target);
            SpreadDisease(target);
            OnEnemyDied(target.transform.position);
        }

        /// <summary>Bir düşman öldü: Kemik Kalkanı'nın olasılığıyla ufak iskelet doğar (en fazla MaxSmallSkeletons).</summary>
        public EnemyController OnEnemyDied(Vector2 at)
        {
            var chance = Equipment.Effect(EquipmentEffect.CorpseSkeletonChance);
            if (chance <= 0f || SmallSkeletonCount >= MaxSmallSkeletons || Roll() >= chance)
                return null;
            var small = SpawnCompanion(CompanionKind.Small, at);
            if (small != null)
            {
                smallSkeletons.Add(small);
                SfxPlayer.Play(SfxId.SkeletonSummon, at);
            }
            return small;
        }

        /// <summary>Yaşayan yoldaşların saldırı hızını takılı eşyaya göre günceller (her karede).</summary>
        private void UpdateCompanions()
        {
            if (summoned.Count == 0 && smallSkeletons.Count == 0)
                return;
            var speed = CompanionSpeedMultiplier;
            foreach (var ally in summoned.Values)
                if (IsAlive(ally))
                    ally.SetAttackSpeed(speed);
            foreach (var ally in smallSkeletons)
                if (IsAlive(ally))
                    ally.SetAttackSpeed(speed);
        }
    }
}
