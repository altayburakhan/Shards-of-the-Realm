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
    /// Buz Kılıcı vurduğunu yavaşlatır; mordan itibaren Z ile önüne buz dalgası gönderir (turuncuda zaten yavaş olanlar
    /// donar). Buz Kalkanı'yla başarılı blok saldırana buzlanma işler. Buz takımında yavaşlamış düşmanların vuruşu azalır.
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
        /// <summary>Buz dalgası: menzil (birim), açı (derece), yavaşlatma ve bekleme süresi (sn).</summary>
        public const float IceWaveRange = 3f;
        public const float IceWaveArc = 90f;
        public const float IceWaveSlow = 0.5f;
        public const float IceWaveCooldown = 8f;
        public const float IceWaveFps = 16f;

        [Tooltip("Efektlerin malzemesi (ışıktan etkilenmeyen sprite malzemesi; boşsa kılıç izininki).")]
        [SerializeField] private Material effectMaterial;
        [Tooltip("Buz dalgasının kareleri (PixelLab; sağa doğru, çapa ortada, 52 piksel = 1 birim: menzile denk).")]
        [SerializeField] private Sprite[] iceWaveFrames = new Sprite[0];

        private static readonly Collider2D[] Hits = new Collider2D[32];
        private readonly List<Health> targets = new List<Health>();
        private readonly Dictionary<string, float> boostEnds = new Dictionary<string, float>();
        private readonly List<string> expired = new List<string>();
        private PlayerEquipment equipment;
        private PlayerCombat combat;
        private PlayerUpgrades upgrades;
        private PlayerInputReader input;
        private float specialReadyAt = float.NegativeInfinity;

        private PlayerEquipment Equipment => equipment != null ? equipment : equipment = GetComponent<PlayerEquipment>();

        public void SetEffectMaterial(Material material) => effectMaterial = material;

        public void SetIceWaveFrames(Sprite[] frames) => iceWaveFrames = frames ?? new Sprite[0];

        public Sprite[] IceWaveFrames => iceWaveFrames;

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

        /// <summary>Hasar oranla azalır; en az 1 kalır (hasarsız vuruş hasarsız kalır).</summary>
        public static int ReduceFraction(int amount, float fraction) =>
            amount <= 0 || fraction <= 0f ? amount : Mathf.Max(1, Mathf.RoundToInt(amount * (1f - Mathf.Clamp01(fraction))));

        public DamageInfo Filter(DamageInfo hit)
        {
            var amount = hit.Amount;
            var slowed = Equipment.SetEffect(EquipmentEffect.SetSlowedDamageReduction);
            if (slowed > 0f && hit.Source != null && Chill.IsSlowedNow(hit.Source.GetComponentInParent<Health>()))
                amount = ReduceFraction(amount, slowed);
            amount = ReduceFlat(amount, Equipment.SetEffect(EquipmentEffect.SetFlatDamageReduction));
            return amount != hit.Amount ? hit.With(amount, hit.Knockback) : hit;
        }

        /// <summary>Kılıç bir düşmana indi: Buz Kılıcı yavaşlatır.</summary>
        public void OnSwordHit(Health target, int dealt)
        {
            if (dealt <= 0 || target == null)
                return;
            var slow = Equipment.Effect(EquipmentEffect.HitSlow);
            if (slow > 0f)
                Chill.Apply(target, slow, Equipment.Effect(EquipmentEffect.HitSlowSeconds));
        }

        /// <summary>Başarılı blok: Buz Kalkanı saldırana bir buzlanma yükü işler (3 yük dondurur).</summary>
        public void OnBlocked(DamageInfo hit)
        {
            if (Equipment.Effect(EquipmentEffect.BlockFrost) <= 0f || hit.Source == null)
                return;
            var attacker = hit.Source.GetComponentInParent<Health>();
            if (attacker == null || attacker.IsDead || attacker.Faction == Faction.Player)
                return;
            Chill.On(attacker).AddFrost(Equipment.Effect(EquipmentEffect.FreezeSeconds),
                Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.ThawDamage)), gameObject);
        }

        /// <summary>Takılı kılıcın Z yeteneği var mı (Buz Kılıcı mordan itibaren)?</summary>
        public bool HasSpecial => Equipment.Effect(EquipmentEffect.IceWaveSeconds) > 0f;

        public float SpecialCooldownSeconds => HasSpecial ? IceWaveCooldown : 0f;
        public float SpecialCooldownRemaining => Mathf.Max(0f, specialReadyAt - Time.time);

        /// <summary>Z yeteneğinin açıklaması (HUD); yoksa null.</summary>
        public string SpecialDescription
        {
            get
            {
                var seconds = Equipment.Effect(EquipmentEffect.IceWaveSeconds);
                if (seconds <= 0f)
                    return null;
                var text = $"Buz dalgası: önündeki düşmanları {seconds:0.#} sn %{Mathf.RoundToInt(IceWaveSlow * 100f)} yavaşlatır";
                if (Equipment.Effect(EquipmentEffect.IceWaveFreezes) > 0f)
                    text += "\nzaten yavaş olanlar donar";
                return text + $"\nBekleme {IceWaveCooldown:0.#} sn";
            }
        }

        /// <summary>Z: yetenek varsa ve bekleme bittiyse kullanır.</summary>
        public bool TrySpecial()
        {
            if (!HasSpecial || Time.time < specialReadyAt)
                return false;
            specialReadyAt = Time.time + IceWaveCooldown;
            var aim = Combat != null ? Combat.Aim : Vector2.down;
            IceWave(transform.position, aim);
            return true;
        }

        /// <summary>
        /// Buz dalgası: önündeki konide düşmanlar IceWaveSeconds boyunca yavaşlar; turuncuda zaten yavaş olanlar aynı süre
        /// donar. İsabet sayısını döner.
        /// </summary>
        public int IceWave(Vector2 origin, Vector2 aim)
        {
            var seconds = Equipment.Effect(EquipmentEffect.IceWaveSeconds);
            if (seconds <= 0f)
                return 0;
            var freezes = Equipment.Effect(EquipmentEffect.IceWaveFreezes) > 0f;
            MeleeHitScanner.FindTargets(origin, aim, IceWaveRange, IceWaveArc, Faction.Enemy, targets);
            foreach (var target in targets)
            {
                if (freezes && Chill.IsSlowedNow(target))
                    Chill.On(target).Freeze(seconds, 0, gameObject);
                Chill.Apply(target, IceWaveSlow, seconds);
            }
            SfxPlayer.Play(SfxId.IceWave, origin);
            if (iceWaveFrames.Length > 0)
                EffectFlipbook.Play(iceWaveFrames, origin, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, IceWaveFps,
                    EffectMaterial, EquipmentVfx.SortingOrder);
            else
                EquipmentVfx.Cone(origin, aim, IceWaveRange, IceWaveArc, EquipmentVfx.FrostColor, EffectMaterial);
            return targets.Count;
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
            {
                Combat.BrokeTrap += OnTrapBroken;
                Combat.HitLanded += OnHitLanded;
                Combat.Blocked += OnBlocked;
            }
            input = GetComponent<PlayerInputReader>();
            if (input != null)
                input.SpecialPressed += OnSpecialPressed;
        }

        private void OnDisable()
        {
            if (Combat != null)
            {
                Combat.BrokeTrap -= OnTrapBroken;
                Combat.HitLanded -= OnHitLanded;
                Combat.Blocked -= OnBlocked;
            }
            if (input != null)
                input.SpecialPressed -= OnSpecialPressed;
        }

        private void OnHitLanded(Health target, Vector2 direction, float knockback, int dealt) => OnSwordHit(target, dealt);

        private void OnSpecialPressed() => TrySpecial();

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
