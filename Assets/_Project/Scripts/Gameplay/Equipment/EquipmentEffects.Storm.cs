using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Şimşek takımı: Şimşek Kılıcı'nın vuruşu olasılıkla zincirleme yıldırım oluşturur (vuruşun yarısı kadar hasar, en
    /// fazla N düşman arasında atlar); maviden itibaren hedefe yıldırım da düşürebilir (ek hasar, yakındakilere yarısı).
    /// Mordan itibaren Z iki olasılığı süre boyunca artırır. Şimşek Kalkanı yıldırım hasarına direnç verir ve her başarılı
    /// blokta yıldırım hasarını artıran bir yük biriktirir. Takımda zincirin bağladığı düşmanlar bir süre bağlı kalır:
    /// birine verilen hasar hepsine verilir.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Yıldırımın düşmandan düşmana atlayabildiği en uzak mesafe ve düşen yıldırımın sıçrama yarıçapı (birim).</summary>
        public const float ChainJumpRange = 3f;
        public const float StrikeJumpRange = 2.5f;
        public const float StormSurgeCooldown = 15f;
        public const float LightningFps = 16f;
        /// <summary>Zincir görselinin boyu (birim): iki düşman arası buna göre uzatılır.</summary>
        public const float ChainArtLength = 2f;
        /// <summary>Düşen yıldırımın yere değdiği yer: hedefin ayakları (merkezine göre, birim).</summary>
        public static readonly Vector2 StrikeFeetOffset = new Vector2(0f, -0.4f);

        [Tooltip("İki düşman arasındaki yıldırımın kareleri (sağa doğru, çapa ortada; boyu ChainArtLength).")]
        [SerializeField] private Sprite[] chainFrames = new Sprite[0];
        [Tooltip("Hedefe düşen yıldırımın kareleri (çapa ortada: hedefin ayakları).")]
        [SerializeField] private Sprite[] strikeFrames = new Sprite[0];
        [Tooltip("Z sürerken oyuncunun çevresinde dönen yıldırımlar (döngü, çapa ortada).")]
        [SerializeField] private Sprite[] surgeFrames = new Sprite[0];

        private static readonly List<(HashSet<Health> group, float until)> Links = new List<(HashSet<Health>, float)>();
        private static bool spreadingLink;
        private static bool listeningForLinks;

        private float surgeUntil = float.NegativeInfinity;
        private int blockLightningStacks;
        private float blockLightningUntil = float.NegativeInfinity;
        private EffectFlipbook surgeVisual;

        public Sprite[] ChainFrames => chainFrames;
        public Sprite[] StrikeFrames => strikeFrames;
        public Sprite[] SurgeFrames => surgeFrames;
        public bool IsSurging => Time.time < surgeUntil;

        /// <summary>Şu anki blok yükü (süresi geçtiyse 0).</summary>
        public int BlockLightningStacks => Time.time < blockLightningUntil ? blockLightningStacks : 0;

        /// <summary>Yıldırım hasarının çarpanı: blok yükleri.</summary>
        public float LightningMultiplier =>
            1f + BlockLightningStacks * Equipment.Effect(EquipmentEffect.BlockLightningBonus);

        private float SurgeBonus => IsSurging ? Equipment.Effect(EquipmentEffect.StormSurgeBonus) : 0f;

        public float ChainChance => Equipment.Effect(EquipmentEffect.ChainLightningChance) +
                                    (Equipment.Effect(EquipmentEffect.ChainLightningChance) > 0f ? SurgeBonus : 0f);

        public float StrikeChance => Equipment.Effect(EquipmentEffect.LightningStrikeChance) +
                                     (Equipment.Effect(EquipmentEffect.LightningStrikeChance) > 0f ? SurgeBonus : 0f);

        public void SetStormFrames(Sprite[] chain, Sprite[] strike, Sprite[] surge)
        {
            chainFrames = chain ?? new Sprite[0];
            strikeFrames = strike ?? new Sprite[0];
            surgeFrames = surge ?? new Sprite[0];
        }

        /// <summary>İki düşman aynı yıldırım bağında mı (takım bonusu)?</summary>
        public static bool AreLinked(Health a, Health b)
        {
            foreach (var (group, until) in Links)
                if (Time.time < until && group.Contains(a) && group.Contains(b))
                    return true;
            return false;
        }

        private void StormOnHit(Health target, int dealt)
        {
            if (ChainChance > 0f && Roll() < ChainChance)
                ChainLightning(target, Mathf.Max(1, dealt / 2));
            if (StrikeChance > 0f && Roll() < StrikeChance)
                LightningStrike(target);
        }

        private int Lightning(int damage) => Mathf.Max(1, Mathf.RoundToInt(damage * LightningMultiplier));

        private static void HitWithLightning(Health target, int damage, Vector2 from, GameObject source) =>
            target.TakeDamage(new DamageInfo(damage, (Vector2)target.transform.position - from, 0f, source, false,
                DamageKind.Lightning));

        /// <summary>
        /// Zincirleme yıldırım: vurulandan başlayıp en yakın düşmana atlaya atlaya en fazla N düşman (vurulan dahil);
        /// vurulan dışındakiler damage alır. Takımda zincirdekiler bağlanır. Zincirdeki düşman sayısını döner.
        /// </summary>
        public int ChainLightning(Health first, int damage)
        {
            var count = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.ChainLightningTargets));
            if (first == null || count <= 0)
                return 0;
            var chain = new List<Health> { first };
            var current = first;
            while (chain.Count < count)
            {
                MeleeHitScanner.FindTargets(current.transform.position, Vector2.right, ChainJumpRange, 360f, Faction.Enemy, targets);
                Health next = null;
                var best = float.MaxValue;
                foreach (var candidate in targets)
                {
                    var distance = Vector2.Distance(candidate.transform.position, current.transform.position);
                    if (!chain.Contains(candidate) && !candidate.IsDead && distance < best)
                    {
                        best = distance;
                        next = candidate;
                    }
                }
                if (next == null)
                    break;
                ShowBolt(current.transform.position, next.transform.position);
                HitWithLightning(next, Lightning(damage), current.transform.position, gameObject);
                chain.Add(next);
                current = next;
            }
            if (chain.Count > 1)
                SfxPlayer.Play(SfxId.LightningChain, first.transform.position);
            var link = Equipment.SetEffect(EquipmentEffect.SetChainLinkSeconds);
            if (link > 0f && chain.Count > 1)
            {
                Links.Add((new HashSet<Health>(chain), Time.time + link));
                // Bağlı düşmanların hasarını dinle (bir kez; bağ yokken hiçbir şey yapmaz).
                if (!listeningForLinks)
                {
                    Health.AnyDamaged += SpreadLinkedDamage;
                    listeningForLinks = true;
                }
            }
            return chain.Count;
        }

        /// <summary>Düşen yıldırım: hedefe ek hasar, en yakın N düşmana yarısı. Vurulan sayısını döner.</summary>
        public int LightningStrike(Health target)
        {
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.LightningStrikeDamage));
            if (target == null || damage <= 0)
                return 0;
            var at = (Vector2)target.transform.position;
            HitWithLightning(target, Lightning(damage), at + Vector2.up, gameObject);
            var jumps = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.LightningStrikeJumps));
            MeleeHitScanner.FindTargets(at, Vector2.right, StrikeJumpRange, 360f, Faction.Enemy, targets);
            targets.Remove(target);
            targets.Sort((a, b) => Vector2.Distance(a.transform.position, at).CompareTo(Vector2.Distance(b.transform.position, at)));
            var hit = 1;
            foreach (var other in targets.ToArray())
            {
                if (hit > jumps)
                    break;
                ShowBolt(at, other.transform.position);
                HitWithLightning(other, Lightning(Mathf.Max(1, damage / 2)), at, gameObject);
                hit++;
            }
            SfxPlayer.Play(SfxId.LightningStrike, at);
            if (strikeFrames.Length > 0)
                EffectFlipbook.Play(strikeFrames, at + StrikeFeetOffset, 0f, LightningFps, EffectMaterial,
                    EquipmentVfx.SortingOrder);
            return hit;
        }

        /// <summary>Fırtına (Z): iki yıldırım olasılığı StormSurgeSeconds boyunca StormSurgeBonus kadar artar.</summary>
        public void StormSurge()
        {
            var seconds = Equipment.Effect(EquipmentEffect.StormSurgeSeconds);
            if (seconds <= 0f)
                return;
            surgeUntil = Time.time + seconds;
            SfxPlayer.Play(SfxId.StormSurge, transform.position);
            if (surgeVisual != null)
                DestroyImmediate(surgeVisual.gameObject);
            surgeVisual = EffectFlipbook.PlayLoop(surgeFrames, transform, LightningFps, seconds, EffectMaterial,
                EquipmentVfx.SortingOrder);
        }

        /// <summary>Şimşek Kalkanı: başarılı blok yıldırım hasarını artıran bir yük ekler (süre yenilenir).</summary>
        private void StormOnBlock()
        {
            var max = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.BlockLightningStacks));
            if (max <= 0)
                return;
            blockLightningStacks = Mathf.Min(max, BlockLightningStacks + 1);
            blockLightningUntil = Time.time + Equipment.Effect(EquipmentEffect.BlockLightningSeconds);
        }

        private int StormFilter(DamageInfo hit, int amount) =>
            hit.Kind == DamageKind.Lightning ? ReduceFraction(amount, Equipment.Effect(EquipmentEffect.LightningResistance)) : amount;

        /// <summary>Bağlı düşmanlardan birine verilen hasar bağdaki diğerlerine de verilir (Health.AnyDamaged).</summary>
        private static void SpreadLinkedDamage(Health target, DamageInfo hit, int dealt)
        {
            if (spreadingLink || dealt <= 0 || target == null || target.Faction != Faction.Enemy || Links.Count == 0)
                return;
            Links.RemoveAll(l => Time.time >= l.until);
            spreadingLink = true;
            try
            {
                foreach (var (group, _) in Links.ToArray())
                {
                    if (!group.Contains(target))
                        continue;
                    foreach (var other in group)
                        if (other != null && other != target && !other.IsDead)
                            other.TakeDamageOverTime(dealt, hit.Source, DamageKind.Lightning);
                }
            }
            finally
            {
                spreadingLink = false;
            }
        }

        /// <summary>Bağları temizler (testler).</summary>
        public static void ClearLinks() => Links.Clear();

        private void ShowBolt(Vector2 from, Vector2 to)
        {
            if (chainFrames.Length == 0)
                return;
            var delta = to - from;
            var bolt = EffectFlipbook.Play(chainFrames, (from + to) / 2f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg,
                LightningFps, EffectMaterial, EquipmentVfx.SortingOrder);
            if (bolt != null)
                bolt.transform.localScale = new Vector3(Mathf.Max(0.1f, delta.magnitude / ChainArtLength), 1f, 1f);
        }
    }
}
