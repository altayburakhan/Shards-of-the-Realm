using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Anka takımı (efsane). Anka Kılıcı: düşmana isabet eden her savurma 1 Alev (en fazla 4, maviden itibaren 3; SHA-211); sınırdayken
    /// sonraki savurma bütün Alevleri tüketir, ana hedefe ek ateş hasarı ve küçük alanda patlama. Yeşilden itibaren patlamada
    /// ölen başına 1 Alev geri gelir ve patlama zırhı yoksayar; turuncuda patlamada ölen her düşman sonraki patlamaya %15.
    /// Mordan itibaren Z imlece Anka gönderir (yolundakilere hasar ve yanma; turuncuda Alevler doluysa patlamayı tetikler).
    /// Ölünce bir kez dirilir; yeniden hazır olması için bir sonraki boss yenilmelidir (çukura düşmek diriltmez).
    /// Anka Kalkanı: ölümcül hasarda çevresinde büyük bir patlama (ölenlerin altınları toplanır); alınan her hasar 1 Kül
    /// Enerjisi (en fazla 5); yeşilden itibaren R bütün enerjiyi harcar, süre boyunca alınan hasarın bir kısmı saldırgana
    /// ateş olarak yansır.
    /// </summary>
    public partial class EquipmentEffects : ILethalDamageGuard
    {
        public const float PhoenixBlastRadius = 2f;
        public const float PhoenixKillBoostSeconds = 10f;
        public const int PhoenixKillBoostMax = 10;
        /// <summary>Anka (Z): menzil ve genişlik (birim), hız (birim/sn), yanma süresi (sn), bekleme (sn).</summary>
        public const float PhoenixBoltRange = 7f;
        public const float PhoenixBoltWidth = 1f;
        public const float PhoenixBoltSpeed = 18f;
        public const float PhoenixBoltBurnSeconds = 3f;
        public const float PhoenixBoltCooldown = 6f;
        /// <summary>Diriliş: azami canın bu oranıyla, bu kadar sn dokunulmaz.</summary>
        public const float PhoenixReviveHealth = 0.5f;
        public const float PhoenixReviveInvulnerable = 2f;
        public const int AshEnergyMax = 5;
        public const float AshReflectCooldown = 12f;
        /// <summary>Ölüm patlamasından sonra altınların toplanma gecikmesi (sn; düşmeleri için) ve fazladan yarıçap.</summary>
        public const float PhoenixLootDelay = 0.6f;
        public const float PhoenixLootMargin = 1.5f;
        public const float PhoenixFps = 14f;

        [Tooltip("Anka (Z): sağa uçan ateş (döngü; çapa ortada).")]
        [SerializeField] private Sprite[] phoenixBoltFrames = new Sprite[0];
        [Tooltip("Alev patlaması (bir kez; çapa ortada). Ölüm patlamasında büyütülür.")]
        [SerializeField] private Sprite[] phoenixBlastFrames = new Sprite[0];
        [Tooltip("Küllerinden doğuş (diriliş; bir kez, çapa ayakta).")]
        [SerializeField] private Sprite[] phoenixRebirthFrames = new Sprite[0];
        [Tooltip("Kül yansıması (R; oyuncunun arkasında döngü, çapa ayakta).")]
        [SerializeField] private Sprite[] ashReflectFrames = new Sprite[0];

        /// <summary>Bir dairedeki yerdeki altınları toplar, toplanan sayısını döner (World bağlar: GoldPickup).</summary>
        public static System.Func<Vector2, float, int> CollectLootAround;

        private readonly List<float> phoenixKillBoosts = new List<float>();
        private int phoenixCountedSwing = -1;
        private float lootAt = float.PositiveInfinity;
        private Vector2 lootCenter;
        private float lootRadius;
        private float ashReflectUntil = float.NegativeInfinity;
        private float ashReflectBonus;
        private EffectFlipbook ashAura;

        public Sprite[] PhoenixBoltFrames => phoenixBoltFrames;
        public Sprite[] PhoenixBlastFrames => phoenixBlastFrames;
        public Sprite[] PhoenixRebirthFrames => phoenixRebirthFrames;
        public Sprite[] AshReflectFrames => ashReflectFrames;

        public void SetPhoenixFrames(Sprite[] bolt, Sprite[] blast, Sprite[] rebirth, Sprite[] ash)
        {
            phoenixBoltFrames = bolt ?? new Sprite[0];
            phoenixBlastFrames = blast ?? new Sprite[0];
            phoenixRebirthFrames = rebirth ?? new Sprite[0];
            ashReflectFrames = ash ?? new Sprite[0];
        }

        /// <summary>Biriken Alev.</summary>
        public int PhoenixFlames { get; private set; }

        /// <summary>Alev sınırı (Anka Kılıcı yoksa 0).</summary>
        public int PhoenixFlameMax => Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.PhoenixFlameMax));

        /// <summary>Diriliş hazır mı (her koşuda bir kez; boss yenilince yeniden).</summary>
        public bool PhoenixReviveReady { get; private set; } = true;

        /// <summary>Biriken Kül Enerjisi.</summary>
        public int AshEnergy { get; private set; }

        public bool IsAshReflecting => Time.time < ashReflectUntil;

        /// <summary>Sonraki patlamayı güçlendiren (süresi geçmemiş) yük sayısı.</summary>
        public int PhoenixKillBoosts
        {
            get
            {
                phoenixKillBoosts.RemoveAll(until => Time.time >= until);
                return phoenixKillBoosts.Count;
            }
        }

        private void PhoenixOnHit(Health target)
        {
            var max = PhoenixFlameMax;
            if (max <= 0 || phoenixCountedSwing == swingCount)
                return;
            phoenixCountedSwing = swingCount;
            if (PhoenixFlames >= max)
                PhoenixBlast(target);
            else
                PhoenixFlames++;
        }

        /// <summary>
        /// Alev patlaması: bütün Alevler tükenir; ana hedef ve çevresi ateş hasarı alır. Ölen başına Alev geri gelir
        /// (yeşilden itibaren), turuncuda sonraki patlama güçlenir. Vurulan sayısını döner.
        /// </summary>
        public int PhoenixBlast(Health target)
        {
            PhoenixFlames = 0;
            var boosts = PhoenixKillBoosts;
            phoenixKillBoosts.Clear();
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.PhoenixBlastDamage) *
                                          (1f + boosts * Equipment.Effect(EquipmentEffect.PhoenixKillBoost)));
            var ignoresArmor = Equipment.Effect(EquipmentEffect.PhoenixIgnoreResist) > 0f;
            var center = (Vector2)target.transform.position;
            MeleeHitScanner.FindTargets(center, Vector2.right, PhoenixBlastRadius, 360f, Faction.Enemy, targets);
            if (!targets.Contains(target) && !target.IsDead)
                targets.Add(target);
            var hits = 0;
            var kills = 0;
            foreach (var victim in targets.ToArray())
            {
                if (victim.IsDead)
                    continue;
                // Ana hedef az önce kılıçla vuruldu: vuruş sonrası dokunulmazlığa takılmasın.
                if (victim == target)
                    victim.TakeDamageOverTime(damage, gameObject, DamageKind.Burn);
                else
                    victim.TakeDamage(new DamageInfo(damage, (Vector2)victim.transform.position - center, 0f, gameObject, false,
                        DamageKind.Burn, ignoresArmor));
                hits++;
                if (victim.IsDead)
                    kills++;
            }
            PhoenixFlames = Mathf.Min(PhoenixFlameMax, kills * Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.PhoenixFlameOnKill)));
            if (Equipment.Effect(EquipmentEffect.PhoenixKillBoost) > 0f)
                for (var i = 0; i < kills && phoenixKillBoosts.Count < PhoenixKillBoostMax; i++)
                    phoenixKillBoosts.Add(Time.time + PhoenixKillBoostSeconds);
            SfxPlayer.Play(SfxId.PhoenixBlast, center);
            PlayPhoenixBlast(center, 1f);
            return hits;
        }

        private void PlayPhoenixBlast(Vector2 at, float scale)
        {
            if (phoenixBlastFrames.Length == 0)
                return;
            var blast = EffectFlipbook.Play(phoenixBlastFrames, at, 0f, PhoenixFps, EffectMaterial, EquipmentVfx.SortingOrder);
            if (blast != null)
                blast.transform.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// Anka (Z): imlece doğru alevden bir Anka uçar (duvarda durur); yolundakiler hasar alır ve yanar. Turuncuda Alevler
        /// doluysa ilk vurduğunda Alev patlaması olur. İsabet sayısını döner.
        /// </summary>
        public int PhoenixBolt(Vector2 origin, Vector2 aim)
        {
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.PhoenixBoltDamage));
            if (damage <= 0)
                return 0;
            var direction = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
            var reach = Mathf.Max(0.5f, ClearDistance(origin, direction, PhoenixBoltRange));
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            targets.Clear();
            MeleeHitScanner.FindTargetsInBox(origin + direction * (reach / 2f), new Vector2(reach, PhoenixBoltWidth), angle,
                Faction.Enemy, targets);
            var hits = new List<Health>(targets);
            hits.Sort((a, b) => Vector2.Distance(origin, a.transform.position).CompareTo(Vector2.Distance(origin, b.transform.position)));
            var burn = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.PhoenixBoltBurn));
            var triggers = Equipment.Effect(EquipmentEffect.PhoenixBoltTriggers) > 0f;
            foreach (var target in hits)
            {
                target.TakeDamage(new DamageInfo(damage, direction, 2f, gameObject).WithType(DamageType.Fire));
                if (!target.IsDead && burn > 0)
                    Burn.Ignite(target, PhoenixBoltBurnSeconds, burn, gameObject);
                if (triggers && PhoenixFlameMax > 0 && PhoenixFlames >= PhoenixFlameMax && !target.IsDead)
                    PhoenixBlast(target);
            }
            SfxPlayer.Play(SfxId.PhoenixBolt, origin);
            if (phoenixBoltFrames.Length > 0 && Application.isPlaying)
            {
                var holder = new GameObject("PhoenixBolt");
                holder.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, 0f, angle));
                var bolt = EffectFlipbook.PlayLoop(phoenixBoltFrames, holder.transform, PhoenixFps, reach / PhoenixBoltSpeed,
                    EffectMaterial, EquipmentVfx.SortingOrder);
                if (bolt != null)
                    bolt.transform.rotation = holder.transform.rotation;
                EffectMover.Launch(holder, direction * PhoenixBoltSpeed, reach / PhoenixBoltSpeed);
            }
            return hits.Count;
        }

        /// <summary>
        /// Ölümcül hasar (Health): Anka Kalkanı çevresinde büyük bir patlama yaratır; Anka Kılıcı hazırsa oyuncu dirilir.
        /// Dirildiyse true.
        /// </summary>
        public bool PreventDeath(Health health)
        {
            var blast = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.PhoenixDeathBlastDamage));
            if (blast > 0)
                PhoenixDeathBlast(blast, Equipment.Effect(EquipmentEffect.PhoenixDeathBlastRadius));
            if (Equipment.Effect(EquipmentEffect.PhoenixRevive) <= 0f || !PhoenixReviveReady)
                return false;
            PhoenixReviveReady = false;
            var target = Mathf.CeilToInt(health.Max * PhoenixReviveHealth);
            if (health.Current < target)
                health.Heal(target - health.Current);
            health.GrantInvulnerability(PhoenixReviveInvulnerable);
            SfxPlayer.Play(SfxId.PhoenixRebirth, transform.position);
            if (phoenixRebirthFrames.Length > 0)
                EffectFlipbook.Play(phoenixRebirthFrames, transform.position, 0f, PhoenixFps, EffectMaterial,
                    EquipmentVfx.SortingOrder);
            return true;
        }

        private void PhoenixDeathBlast(int damage, float radius)
        {
            var center = (Vector2)transform.position;
            MeleeHitScanner.FindTargets(center, Vector2.right, radius, 360f, Faction.Enemy, targets);
            foreach (var victim in targets.ToArray())
                victim.TakeDamage(new DamageInfo(damage, (Vector2)victim.transform.position - center, 4f, gameObject, false,
                    DamageKind.Burn));
            lootAt = Time.time + PhoenixLootDelay;
            lootCenter = center;
            lootRadius = radius + PhoenixLootMargin;
            SfxPlayer.Play(SfxId.PhoenixBlast, center);
            PlayPhoenixBlast(center, radius / PhoenixBlastRadius);
        }

        /// <summary>Ölüm patlamasında ölenlerin düşürdüğü altınlar toplanır. Toplanan sayısını döner.</summary>
        public int CollectBlastLoot()
        {
            lootAt = float.PositiveInfinity;
            return CollectLootAround != null ? CollectLootAround(lootCenter, lootRadius) : 0;
        }

        /// <summary>Boss yenilince diriliş yeniden hazır olur (Health.AnyDamaged).</summary>
        private void PhoenixOnAnyDamage(Health target, DamageInfo hit, int dealt)
        {
            if (target != null && target.IsDead && dealt > 0 && target.GetComponent<BossController>() != null)
                PhoenixReviveReady = true;
        }

        /// <summary>Oyuncu hasar aldı: Kül Enerjisi birikir; yansıma sürüyorsa hasarın bir kısmı saldırgana ateş olur.</summary>
        public void PhoenixOnHurt(DamageInfo hit, int dealt)
        {
            if (dealt <= 0)
                return;
            if (Equipment.Effect(EquipmentEffect.PhoenixAshEnergy) > 0f)
                AshEnergy = Mathf.Min(AshEnergyMax, AshEnergy + 1);
            if (!IsAshReflecting || hit.Source == null)
                return;
            var attacker = hit.Source.GetComponentInParent<Health>();
            if (attacker == null || attacker.IsDead || attacker.Faction != Faction.Enemy)
                return;
            var reflected = Mathf.RoundToInt(dealt * Equipment.Effect(EquipmentEffect.AshReflectFraction) * (1f + ashReflectBonus));
            if (reflected > 0)
                attacker.TakeDamageOverTime(reflected, gameObject, DamageKind.Burn);
        }

        /// <summary>
        /// Kül yansıması (R): bütün Kül Enerjisi harcanır; taban + yük başına süre boyunca alınan hasarın bir kısmı
        /// saldırgana ateş olarak yansır (mordan itibaren her yük yansımayı güçlendirir). Süreyi döner.
        /// </summary>
        public float StartAshReflect()
        {
            var seconds = Equipment.Effect(EquipmentEffect.AshReflectSeconds) +
                          AshEnergy * Equipment.Effect(EquipmentEffect.AshReflectPerEnergy);
            if (Equipment.Effect(EquipmentEffect.AshReflectSeconds) <= 0f)
                return 0f;
            ashReflectBonus = AshEnergy * Equipment.Effect(EquipmentEffect.AshReflectEnergyBonus);
            AshEnergy = 0;
            ashReflectUntil = Time.time + seconds;
            SfxPlayer.Play(SfxId.AshReflect, transform.position);
            if (ashAura != null)
                DestroyImmediateOrLater(ashAura.gameObject);
            ashAura = null;
            if (ashReflectFrames.Length > 0)
            {
                ashAura = EffectFlipbook.PlayLoop(ashReflectFrames, transform, PhoenixFps, seconds, EffectMaterial,
                    EquipmentVfx.SortingOrder);
                // Küller oyuncunun arkasında yükselir.
                var body = GetComponentInChildren<SpriteRenderer>();
                if (ashAura != null && body != null && ashAura.TryGetComponent(out SpriteRenderer aura))
                {
                    aura.sortingLayerID = body.sortingLayerID;
                    aura.sortingOrder = body.sortingOrder - 1;
                }
            }
            return seconds;
        }

        private void UpdatePhoenix()
        {
            if (Time.time >= lootAt)
                CollectBlastLoot();
        }

        /// <summary>Alevleri, enerjiyi ve dirilişi sıfırlar (testler, yeni koşu).</summary>
        public void ResetPhoenix()
        {
            PhoenixFlames = 0;
            AshEnergy = 0;
            PhoenixReviveReady = true;
            phoenixKillBoosts.Clear();
            ashReflectUntil = float.NegativeInfinity;
        }
    }
}
