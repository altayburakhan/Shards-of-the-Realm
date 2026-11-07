using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Deniz takımı: Deniz Kılıcı'yla (yeşilden itibaren) her saldırı bir Su Yükü verir; yükler dolunca sonraki saldırı Su
    /// Yenilemesi başlatır (süre boyunca saniyede can) ve maviden itibaren vurduğu ilk düşmana ek hasar verir. Mordan
    /// itibaren Z ile imleç yönünde düşmanları delip geçen bir su jeti fırlatılır; vurduğu her düşman ayrı bir Su Yenilemesi
    /// başlatır (yenilemeler birikir). Deniz Kalkanı'yla bloklanan saldırgan geri itilir. Takımda yenilemeler uzar.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Su jeti (Z): uzunluk ve genişlik (birim), bekleme (sn).</summary>
        public const float WaterJetRange = 6f;
        public const float WaterJetWidth = 0.6f;
        public const float WaterJetCooldown = 8f;
        public const float WaterJetFps = 16f;
        /// <summary>Su jeti görselinin uzunluğu (birim).</summary>
        public const float WaterJetArtLength = 6f;
        /// <summary>Blok itmesinin süresi (sn).</summary>
        public const float BlockPushSeconds = 0.25f;

        [Tooltip("Su jetinin (Z) kareleri (sağa doğru, çapa ortada).")]
        [SerializeField] private Sprite[] waterJetFrames = new Sprite[0];
        [Tooltip("Su Yenilemesi sürerken ayaklardan yükselen kabarcıklar (döngü; çapa ayakta).")]
        [SerializeField] private Sprite[] waterRegenFrames = new Sprite[0];

        public const float WaterRegenFps = 12f;

        private EffectFlipbook waterRegenLoop;

        private readonly List<(int perSecond, float until, float next)> waterRegens = new List<(int, float, float)>();
        private int waterStacks;
        private bool waterCharged;
        private int waterChargedSwing = -1;

        public Sprite[] WaterJetFrames => waterJetFrames;
        public Sprite[] WaterRegenFrames => waterRegenFrames;

        /// <summary>Su Yenilemesi görseli şu an oynuyor mu?</summary>
        public bool IsShowingWaterRegen => waterRegenLoop != null;
        public int WaterStacks => waterStacks;

        public void SetSeaFrames(Sprite[] jet, Sprite[] regen = null)
        {
            waterJetFrames = jet ?? new Sprite[0];
            waterRegenFrames = regen ?? new Sprite[0];
        }

        /// <summary>Süren Su Yenilemelerinin saniyedeki toplam canı.</summary>
        public int WaterRegenPerSecondNow
        {
            get
            {
                var total = 0;
                foreach (var (perSecond, until, _) in waterRegens)
                    if (Time.time < until)
                        total += perSecond;
                return total;
            }
        }

        private void SeaOnAttack()
        {
            var max = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.WaterStackMax));
            if (max <= 0)
            {
                waterStacks = 0;
                waterCharged = false;
                return;
            }
            if (waterStacks >= max)
            {
                waterStacks = 0;
                waterCharged = true;
                waterChargedSwing = swingCount;
                StartWaterRegen();
            }
            else
            {
                waterStacks++;
                waterCharged = false;
            }
        }

        private void SeaOnHit(Health target)
        {
            if (!waterCharged || waterChargedSwing != swingCount)
                return;
            waterCharged = false;
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.WaterBurstDamage));
            if (damage > 0 && !target.IsDead)
                target.TakeDamageOverTime(damage, gameObject);
        }

        /// <summary>Bir Su Yenilemesi başlatır (öncekilerle birikir; takımda uzar).</summary>
        public void StartWaterRegen()
        {
            var perSecond = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.WaterRegenPerSecond));
            var seconds = Equipment.Effect(EquipmentEffect.WaterRegenSeconds) + Equipment.SetEffect(EquipmentEffect.SetWaterRegenSeconds);
            if (perSecond <= 0 || seconds <= 0f)
                return;
            waterRegens.Add((perSecond, Time.time + seconds, Time.time + 1f));
            ShowWaterRegen();
        }

        /// <summary>Kabarcıklar en geç biten Su Yenilemesine kadar ayaklarda döner (yenisi gelince süre uzar).</summary>
        private void ShowWaterRegen()
        {
            if (waterRegenFrames.Length == 0)
                return;
            var until = Time.time;
            foreach (var (_, end, _) in waterRegens)
                until = Mathf.Max(until, end);
            if (waterRegenLoop != null)
                DestroyImmediateOrLater(waterRegenLoop.gameObject);
            waterRegenLoop = EffectFlipbook.PlayLoop(waterRegenFrames, transform, WaterRegenFps, until - Time.time, EffectMaterial,
                EquipmentVfx.SortingOrder);
            if (waterRegenLoop == null)
                return;
            // Ayak hizası: gövde görselinin alt kenarı.
            var body = GetComponentInChildren<SpriteRenderer>();
            if (body != null && body.sprite != null)
                waterRegenLoop.transform.position = new Vector3(transform.position.x, body.bounds.min.y + 0.1f, transform.position.z);
        }

        /// <summary>Su Yenilemelerinin saniyelik iyileştirmesi (Update'ten; testlerde elle). İyileşen canı döner.</summary>
        public int TickWaterRegen(bool now = false)
        {
            if (waterRegens.Count == 0 || !TryGetComponent(out Health health))
                return 0;
            var healed = 0;
            for (var i = waterRegens.Count - 1; i >= 0; i--)
            {
                var (perSecond, until, next) = waterRegens[i];
                if (!now && Time.time < next)
                    continue;
                healed += health.Heal(perSecond);
                next += 1f;
                if (next > until + 0.001f)
                    waterRegens.RemoveAt(i);
                else
                    waterRegens[i] = (perSecond, until, next);
            }
            return healed;
        }

        /// <summary>Su jeti (Z): nişan yönünde düşmanları delip geçer; her isabet bir Su Yenilemesi başlatır. İsabet sayısı.</summary>
        public int WaterJet(Vector2 origin, Vector2 aim)
        {
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.WaterJetDamage));
            if (damage <= 0)
                return 0;
            var direction = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            targets.Clear();
            MeleeHitScanner.FindTargetsInBox(origin + direction * (WaterJetRange / 2f), new Vector2(WaterJetRange, WaterJetWidth),
                angle, Faction.Enemy, targets);
            foreach (var target in targets.ToArray())
            {
                target.TakeDamage(new DamageInfo(damage, direction, 3f, gameObject).WithType(DamageType.Water));
                StartWaterRegen();
            }
            SfxPlayer.Play(SfxId.WaterJet, origin);
            if (waterJetFrames.Length > 0)
                EffectFlipbook.Play(waterJetFrames, origin, angle, WaterJetFps, EffectMaterial, EquipmentVfx.SortingOrder);
            return targets.Count;
        }

        /// <summary>Deniz Kalkanı: bloklanan saldırgan geri itilir.</summary>
        private void SeaOnBlock(Health attacker)
        {
            var distance = Equipment.Effect(EquipmentEffect.BlockPushDistance);
            if (distance <= 0f || !attacker.TryGetComponent(out Stagger stagger))
                return;
            var away = (Vector2)(attacker.transform.position - transform.position);
            if (away.sqrMagnitude < 0.0001f)
                away = Vector2.up;
            stagger.Apply(away.normalized * (2f * distance / BlockPushSeconds), BlockPushSeconds);
        }
    }
}
