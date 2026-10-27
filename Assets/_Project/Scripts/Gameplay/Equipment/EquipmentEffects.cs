using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Takılı eşyaların tier ve takım etkileri:
    /// Demir takımda gelen her vuruşun hasarı sabit miktar azalır (en az 1 kalır; süreli hasara dokunmaz).
    /// Meteorit Kılıç'ın kırdığı tuzak (maviden itibaren) patlar ve çevresindeki düşmanlara vurur; turuncuda patlama yakındaki
    /// tuzakları da patlatır (zincirleme), patlatılabilen duvar (turuncu Meteorit Kalkan) da patlar. Meteorit takımında
    /// tuzak kırmak ve duvar dikmek kısa süre hasarı artırır.
    /// </summary>
    [RequireComponent(typeof(PlayerEquipment))]
    public class EquipmentEffects : MonoBehaviour, IIncomingDamageFilter
    {
        /// <summary>Takım bonusunun hasar artışı bu kadar sürer (sn).</summary>
        public const float BoostSeconds = 3f;
        /// <summary>Patlamanın düşmanı itmesi.</summary>
        public const float BlastKnockback = 3f;
        public const string TrapBoostKey = "meteorite-trap";
        public const string WallBoostKey = "meteorite-wall";

        [Tooltip("Efektlerin malzemesi (ışıktan etkilenmeyen sprite malzemesi; boşsa kılıç izininki).")]
        [SerializeField] private Material effectMaterial;

        private static readonly Collider2D[] Hits = new Collider2D[32];
        private readonly List<Health> targets = new List<Health>();
        private readonly Dictionary<string, float> boostEnds = new Dictionary<string, float>();
        private readonly List<string> expired = new List<string>();
        private PlayerEquipment equipment;
        private PlayerCombat combat;
        private PlayerUpgrades upgrades;

        private PlayerEquipment Equipment => equipment != null ? equipment : equipment = GetComponent<PlayerEquipment>();

        public void SetEffectMaterial(Material material) => effectMaterial = material;

        public Material EffectMaterial
        {
            get
            {
                if (effectMaterial == null && TryGetComponent(out SwingTrail trail) && trail.Renderer != null)
                    effectMaterial = trail.Renderer.sharedMaterial;
                return effectMaterial;
            }
        }

        /// <summary>Hasardan sabit miktar düşer; en az 1 kalır (hasarsız vuruş hasarsız kalır).</summary>
        public static int ReduceFlat(int amount, float flat) =>
            amount <= 0 || flat <= 0f ? amount : Mathf.Max(1, amount - Mathf.RoundToInt(flat));

        public DamageInfo Filter(DamageInfo hit)
        {
            var flat = Equipment.SetEffect(EquipmentEffect.SetFlatDamageReduction);
            return flat > 0f ? hit.With(ReduceFlat(hit.Amount, flat), hit.Knockback) : hit;
        }

        /// <summary>Hasar artışı süreni (anahtar başına; yenisi süreyi yeniler).</summary>
        public bool IsBoosted(string key) => boostEnds.TryGetValue(key, out var end) && Time.time < end;

        /// <summary>seconds boyunca kılıç hasarı fraction oranında artar (0.2 = %20).</summary>
        public void Boost(string key, float fraction, float seconds)
        {
            if (fraction <= 0f || seconds <= 0f)
                return;
            boostEnds[key] = Time.time + seconds;
            if (Upgrades != null && Upgrades.Stats != null)
                Upgrades.SetTemporaryModifiers(key, new[] { StatModifier.Multiply(PlayerStat.AttackDamage, 1f + fraction) });
        }

        /// <summary>Meteorit takımı: duvar dikildi (kalkan elden çıkmadan önce çağrılır: takım o an tam).</summary>
        public void OnWallPlaced()
        {
            var boost = Equipment.SetEffect(EquipmentEffect.SetWallDamageBoost);
            if (boost > 0f)
                Boost(WallBoostKey, boost, BoostSeconds);
        }

        /// <summary>Kılıç bir tuzağı kırdı: takım bonusu ve (varsa) patlama.</summary>
        public void OnTrapBroken(Vector2 position)
        {
            var boost = Equipment.SetEffect(EquipmentEffect.SetTrapBreakDamageBoost);
            if (boost > 0f)
                Boost(TrapBoostKey, boost, BoostSeconds);
            TrapBlast(position);
        }

        /// <summary>
        /// Kırılan tuzağın patlaması (kılıcın tierine göre): yarıçaptaki düşmanlar hasar alır. Zincirlemede yarıçaptaki
        /// tuzaklar da kırılıp patlar; patlatılabilen duvar da patlar. Kaç patlama olduğunu döner (patlama yoksa 0).
        /// </summary>
        public int TrapBlast(Vector2 position)
        {
            var radius = Equipment.Effect(EquipmentEffect.TrapBlastRadius);
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.TrapBlastDamage));
            if (radius <= 0f || damage <= 0)
                return 0;
            var chain = Equipment.Effect(EquipmentEffect.TrapBlastChain) > 0f;

            var pending = new Queue<Vector2>();
            var reacted = new HashSet<IBlastReactive>();
            pending.Enqueue(position);
            var blasts = 0;
            while (pending.Count > 0)
            {
                var center = pending.Dequeue();
                blasts++;
                Explode(center, radius, damage);

                var count = Physics2D.OverlapCircle(center, radius, ContactFilter2D.noFilter, Hits);
                for (var i = 0; i < count; i++)
                {
                    var collider = Hits[i];
                    if (collider == null)
                        continue;
                    if (chain && collider.GetComponentInParent<IBreakable>() is IBreakable trap && !trap.IsBroken &&
                        trap is Component trapComponent)
                    {
                        var at = (Vector2)trapComponent.transform.position;
                        trap.Break();
                        pending.Enqueue(at);
                    }
                    else if (collider.GetComponentInParent<IBlastReactive>() is IBlastReactive reactive &&
                             reacted.Add(reactive) && reactive is Component reactiveComponent)
                    {
                        var at = (Vector2)reactiveComponent.transform.position;
                        if (reactive.ReactToBlast())
                            pending.Enqueue(at);
                    }
                }
            }
            return blasts;
        }

        private void Explode(Vector2 center, float radius, int damage)
        {
            MeleeHitScanner.FindTargets(center, Vector2.right, radius, 360f, Faction.Enemy, targets);
            foreach (var target in targets)
            {
                var direction = (Vector2)target.transform.position - center;
                target.TakeDamage(new DamageInfo(damage, direction, BlastKnockback, gameObject));
            }
            SfxPlayer.Play(SfxId.BossSlam, center);
            EquipmentVfx.Burst(center, radius, EquipmentVfx.MeteorColor, EffectMaterial);
        }

        private PlayerUpgrades Upgrades => upgrades != null ? upgrades : upgrades = GetComponent<PlayerUpgrades>();

        private PlayerCombat Combat => combat != null ? combat : combat = GetComponent<PlayerCombat>();

        private void OnEnable()
        {
            if (Combat != null)
                Combat.BrokeTrap += OnTrapBroken;
        }

        private void OnDisable()
        {
            if (Combat != null)
                Combat.BrokeTrap -= OnTrapBroken;
        }

        private void Update()
        {
            if (boostEnds.Count == 0)
                return;
            expired.Clear();
            foreach (var pair in boostEnds)
            {
                if (Time.time >= pair.Value)
                    expired.Add(pair.Key);
            }
            foreach (var key in expired)
            {
                boostEnds.Remove(key);
                if (Upgrades != null && Upgrades.Stats != null)
                    Upgrades.SetTemporaryModifiers(key, null);
            }
        }
    }
}
