using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Büyücü giysileri (yalnız büyücüye düşer; Ekipman_Listesi.txt "BÜYÜCÜ GİYSİLERİ"). Dört takım:
    /// - Çırak: Cübbe Sakin Zihin (hasar almadan dolar, sonraki element büyüsü güçlü), Çarık ışınlanma sonrası hız,
    ///   Eldiven Akış (art arda büyüler büyü hızı biriktirir). Takımda ışınlanma Sakin Zihin'i doldurur.
    /// - Ay Dokuma: Cübbe Ay Kalkanı (her büyü geçici kalkan puanı), Pabuç ışınlanınca kalkan ve iten dalga,
    ///   Eldiven Ay Işığı (kalkanlıyken güçlü büyü). Takımda türetme de kalkan verir.
    /// - Yıldız Dokuma: Cübbe Yıldız Yükü (her türetme bir yük, yük başına büyü hasarı), Çizme Kayan Yıldız
    ///   (ışınlanınca vardığın yere yıldız düşer), Eldiven Takımyıldız (yük başına kritik; dolu yükte kesin kritik).
    /// - Hiçlik İpeği: Cübbe Faz Kayması (ışınlanınca hasar azaltma), Çizme Hiçlik Adımı (öldürmek ışınlanmayı
    ///   hızlandırır), Eldiven Pusu (ışınlandıktan sonraki ilk büyü güçlü).
    /// Büyü hasarına eklemeler MageCasting'in sorduğu MageSpellMultiplier'dan, kesin kritik MageForcedCrit'ten.
    /// </summary>
    public partial class WearEffects
    {
        public const float FlowSeconds = 2.5f;
        public const float BlinkSpeedSeconds = 1.5f;
        /// <summary>Büyücü giysilerinin kalkan puanlarının süresi (takım uzatır).</summary>
        public const float WardSeconds = 6f;
        public const float BlinkPushForce = 6f;
        public const float StarChargeSeconds = 8f;
        /// <summary>Yalnız çizme ya da eldiven takılıyken (cübbe yokken) Yıldız Yükü sınırı.</summary>
        public const int DefaultStarChargeMax = 3;
        public const float StarfallRadius = 1.4f;
        public const float AmbushSeconds = 2f;

        private MageCasting mage;
        private float mindHurtAt = float.NegativeInfinity;
        private int flow;
        private float lastFlowAt = float.NegativeInfinity;
        private int starCharges;
        private float lastStarAt = float.NegativeInfinity;
        private float phaseUntil = float.NegativeInfinity;
        private float ambushUntil = float.NegativeInfinity;
        private bool mageSubscribed;
        private readonly Dictionary<string, int> mageGroupState = new Dictionary<string, int>();
        private readonly List<Health> mageTargets = new List<Health>();

        public int Flow => flow;
        public int StarCharges => starCharges;

        /// <summary>Sakin Zihin'in dolma süresi: Akış doluyken giysi takımı kısaltır.</summary>
        public float MindFillSeconds
        {
            get
            {
                var seconds = Wear(EquipmentEffect.MindSeconds);
                if (FlowFull)
                    seconds -= WearSet(EquipmentEffect.WearSetFlowMindEarly);
                return Mathf.Max(0f, seconds);
            }
        }

        public bool MindFull => Wear(EquipmentEffect.MindSeconds) > 0f && Now - mindHurtAt >= MindFillSeconds;

        private int FlowMax => Mathf.RoundToInt(Wear(EquipmentEffect.FlowMax));
        public bool FlowFull => FlowMax > 0 && flow >= FlowMax;

        private bool HasStar => Wear(EquipmentEffect.StarChargeDamage) > 0f || Wear(EquipmentEffect.StarfallDamage) > 0f ||
                                Wear(EquipmentEffect.StarChargeCrit) > 0f;

        public int StarChargeMax => HasStar ? Mathf.Max(DefaultStarChargeMax, Mathf.RoundToInt(Wear(EquipmentEffect.StarChargeMax))) : 0;
        public bool StarFull => StarChargeMax > 0 && starCharges >= StarChargeMax;
        public bool Phasing => Now < phaseUntil;
        public bool AmbushReady => Wear(EquipmentEffect.BlinkAmbushDamage) > 0f && Now < ambushUntil;

        private bool HasWard => effects != null && effects.ShieldPoints > 0;

        /// <summary>Element büyüsünün hasar çarpanı (eklemeler toplanır): Sakin Zihin, Akış, Ay Işığı, Yıldız Yükü, Pusu.</summary>
        public float MageSpellMultiplier
        {
            get
            {
                var bonus = 0f;
                if (MindFull)
                    bonus += Wear(EquipmentEffect.MindDamage);
                if (FlowFull)
                    bonus += Wear(EquipmentEffect.FlowFullDamage);
                if (HasWard)
                    bonus += Wear(EquipmentEffect.WardDamage);
                bonus += Wear(EquipmentEffect.StarChargeDamage) * starCharges;
                if (AmbushReady)
                    bonus += Wear(EquipmentEffect.BlinkAmbushDamage);
                return 1f + bonus;
            }
        }

        /// <summary>Sıradaki element büyüsü kesin kritik mi (dolu Yıldız Yükü ya da takımlı Pusu)?</summary>
        public bool MageForcedCrit =>
            (Wear(EquipmentEffect.StarFullCrit) > 0f && StarFull) ||
            (AmbushReady && WearSet(EquipmentEffect.WearSetAmbushCrit) > 0f);

        private void MageSubscribe()
        {
            if (mageSubscribed)
                return;
            mage = GetComponent<MageCasting>();
            if (mage != null)
            {
                mage.SpellCast += OnMageCast;
                mage.Queue.Combined += OnMageCombined;
            }
            if (dodge != null)
                dodge.Blinked += OnMageBlinked;
            mageSubscribed = true;
        }

        private void MageUnsubscribe()
        {
            if (!mageSubscribed)
                return;
            if (mage != null)
            {
                mage.SpellCast -= OnMageCast;
                mage.Queue.Combined -= OnMageCombined;
            }
            if (dodge != null)
                dodge.Blinked -= OnMageBlinked;
            mageSubscribed = false;
        }

        /// <summary>Büyücü giysilerinin kalkan puanı: süre takımla uzar; en fazla Ay Kalkanı'nın sınırı (yoksa bu kadar).</summary>
        private void AddWard(float amount)
        {
            var points = Mathf.RoundToInt(amount);
            if (points <= 0 || effects == null)
                return;
            var cap = Mathf.Max(Mathf.RoundToInt(Wear(EquipmentEffect.WardMax)), points);
            effects.AddShieldPoints(points, WardSeconds + WearSet(EquipmentEffect.WearSetWardDuration), cap);
        }

        private void AddStarCharges(int amount)
        {
            var max = StarChargeMax;
            if (amount <= 0 || max <= 0)
                return;
            var wasFull = StarFull;
            starCharges = Mathf.Min(max, starCharges + amount);
            lastStarAt = Now;
            if (!wasFull && StarFull && WearSet(EquipmentEffect.WearSetStarBlinkReset) > 0f && dodge != null)
                dodge.RestoreCharges();
        }

        private void OnMageCast(ElementSpell? spell, bool around)
        {
            if (!spell.HasValue)
                return;
            var now = Now;
            if (MindFull)
            {
                mindHurtAt = now;
                AddWard(Wear(EquipmentEffect.MindWard));
            }
            if (Wear(EquipmentEffect.FlowCastSpeed) > 0f)
            {
                flow = now - lastFlowAt <= FlowSeconds ? Mathf.Min(FlowMax, flow + 1) : 1;
                lastFlowAt = now;
            }
            AddWard(Wear(EquipmentEffect.WardPerCast));
            if (Wear(EquipmentEffect.StarFullCrit) > 0f && StarFull)
                starCharges = 0;
            ambushUntil = float.NegativeInfinity;
            if (mage != null && mage.LastCastCritical)
                AddStarCharges(Mathf.RoundToInt(WearSet(EquipmentEffect.WearSetCritStar)));
        }

        private void OnMageCombined(int slot, MagicElement result)
        {
            AddStarCharges(1);
            AddWard(WearSet(EquipmentEffect.WearSetWardDerive));
        }

        private void OnMageBlinked(Vector2 from, Vector2 to)
        {
            var now = Now;
            if (WearSet(EquipmentEffect.WearSetMindBlink) > 0f)
                mindHurtAt = float.NegativeInfinity;
            var speed = Wear(EquipmentEffect.BlinkSpeedBoost);
            if (speed > 0f)
                Timed("blink-speed", StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed), BlinkSpeedSeconds);
            var blinkFlow = Mathf.RoundToInt(WearSet(EquipmentEffect.WearSetBlinkFlow));
            if (blinkFlow > 0 && FlowMax > 0)
            {
                flow = Mathf.Min(FlowMax, flow + blinkFlow);
                lastFlowAt = now;
            }
            AddWard(Wear(EquipmentEffect.BlinkWard));
            BlinkPushAt(to);
            Starfall(to);
            var phase = Wear(EquipmentEffect.PhaseSeconds);
            if (phase > 0f)
                phaseUntil = Mathf.Max(phaseUntil, now + phase);
            if (Wear(EquipmentEffect.BlinkAmbushDamage) > 0f)
                ambushUntil = now + AmbushSeconds;
        }

        /// <summary>Gelgit Adımı: vardığın yerin çevresindeki düşmanlar dışa itilir.</summary>
        private void BlinkPushAt(Vector2 at)
        {
            var radius = Wear(EquipmentEffect.BlinkPush);
            if (radius <= 0f)
                return;
            MeleeHitScanner.FindTargets(at, Vector2.right, radius, 360f, Faction.Enemy, mageTargets);
            foreach (var target in mageTargets)
            {
                if (target == null || !target.TryGetComponent(out Stagger stagger))
                    continue;
                var away = (Vector2)target.transform.position - at;
                stagger.Apply((away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up) * BlinkPushForce, 0.2f);
            }
        }

        /// <summary>Kayan Yıldız: vardığın yere yıldız düşer; yük başına güçlenir, takımda değerse yük verir.</summary>
        private void Starfall(Vector2 at)
        {
            var damage = Mathf.RoundToInt(Wear(EquipmentEffect.StarfallDamage) +
                                          Wear(EquipmentEffect.StarfallPerCharge) * starCharges);
            if (Wear(EquipmentEffect.StarfallDamage) <= 0f || damage <= 0)
                return;
            MeleeHitScanner.FindTargets(at, Vector2.right, StarfallRadius, 360f, Faction.Enemy, mageTargets);
            var hits = 0;
            foreach (var target in mageTargets.ToArray())
            {
                if (target == null || target.IsDead)
                    continue;
                target.TakeDamageOverTime(damage, gameObject);
                hits++;
            }
            if (effects != null && Application.isPlaying)
                effects.PlayStarBurst(at);
            if (hits > 0)
                AddStarCharges(Mathf.RoundToInt(WearSet(EquipmentEffect.WearSetStarfallCharge)));
        }

        /// <summary>Büyücü bir düşman öldürdü (büyüsüyle, yıldızıyla...): Hiçlik Adımı ve takımın fazı.</summary>
        private void MageOnKill()
        {
            var refund = Wear(EquipmentEffect.KillBlinkRefund);
            if (refund > 0f && dodge != null)
                dodge.ShortenCooldown(refund);
            var phase = WearSet(EquipmentEffect.WearSetKillPhase);
            if (phase > 0f)
                phaseUntil = Mathf.Max(phaseUntil, Now + phase);
        }

        private void MageOnHurt() => mindHurtAt = Now;

        /// <summary>Faz Kayması: faz sürerken gelen hasar azalır (en az 1).</summary>
        private int PhaseFilter(int amount)
        {
            var reduction = Wear(EquipmentEffect.PhaseReduction);
            if (!Phasing || reduction <= 0f || amount <= 0)
                return amount;
            return Mathf.Max(1, Mathf.RoundToInt(amount * (1f - Mathf.Clamp01(reduction))));
        }

        /// <summary>Ay Kalkanı (mor): kalkan puanın varken vuruşlar itemez.</summary>
        private bool WardSteadyNow => Wear(EquipmentEffect.WardSteady) > 0f && HasWard;

        private void TickMage()
        {
            var now = Now;
            if (flow > 0 && now - lastFlowAt > FlowSeconds)
                flow = 0;
            if (starCharges > 0 && now - lastStarAt > StarChargeSeconds)
                starCharges = 0;
            var ward = HasWard;

            var flowSpeed = Wear(EquipmentEffect.FlowCastSpeed);
            MageGroup("flow", flowSpeed > 0f ? flow : 0, PlayerStat.AttackSpeed, true, 1f + flowSpeed * flow);
            var mindSpeed = WearSet(EquipmentEffect.WearSetMindCastSpeed);
            MageGroup("mind-full", mindSpeed > 0f && MindFull ? 1 : 0, PlayerStat.AttackSpeed, true, 1f + mindSpeed);
            var wardCrit = Wear(EquipmentEffect.WardCritChance);
            MageGroup("ward-crit", wardCrit > 0f && ward ? 1 : 0, PlayerStat.CritChance, false, wardCrit);
            var wardBlink = WearSet(EquipmentEffect.WearSetWardBlinkCooldown);
            MageGroup("ward-blink", wardBlink > 0f && ward ? 1 : 0, PlayerStat.DodgeCooldown, true, 1f - wardBlink);
            var starCrit = Wear(EquipmentEffect.StarChargeCrit);
            MageGroup("star-crit", starCrit > 0f ? starCharges : 0, PlayerStat.CritChance, false, starCrit * starCharges);
            var phaseSpeed = WearSet(EquipmentEffect.WearSetPhaseSpeed);
            MageGroup("phase-speed", phaseSpeed > 0f && Phasing ? 1 : 0, PlayerStat.MoveSpeed, true, 1f + phaseSpeed);
        }

        private static readonly StatModifier[] NoModifiers = new StatModifier[0];

        /// <summary>
        /// Durumu (0 = kapalı) değişince değer grubunu yeniler; her karede yeniden hesaplatmaz. Değer doğrudan verilir
        /// (yakalayan lambda her kare çöp üretiyordu); değiştirici yalnız durum değişince kurulur.
        /// </summary>
        private void MageGroup(string key, int state, PlayerStat stat, bool multiply, float value)
        {
            mageGroupState.TryGetValue(key, out var was);
            if (was == state)
                return;
            mageGroupState[key] = state;
            if (upgrades == null || upgrades.Stats == null)
                return;
            var modifiers = state == 0 ? NoModifiers
                : new[] { multiply ? StatModifier.Multiply(stat, value) : StatModifier.Add(stat, value) };
            upgrades.SetTemporaryModifiers("wear:" + key, modifiers);
        }
    }
}
