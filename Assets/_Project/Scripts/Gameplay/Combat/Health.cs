using System;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Gelen hasarı Health'e ulaşmadan değiştirebilen bileşenler (ör. kalkan bloğu).
    /// </summary>
    /// <summary>
    /// Ölümcül hasarı son anda karşılayabilen (ör. Anka Kılıcı'nın dirilişi): true dönerse canlı ölmez, o hasar düşülmez.
    /// Guard ölmeden önce yapılacakları (patlama, iyileşme) kendisi yapar.
    /// </summary>
    public interface ILethalDamageGuard
    {
        bool PreventDeath(Health health);
    }

    /// <summary>Süreli hasarın (yanma, zehir, kanama) süzgeci: türüne göre azaltabilir (ör. Kül takımının ateş direnci).</summary>
    public interface IOverTimeDamageFilter
    {
        int FilterOverTime(int amount, DamageKind kind, GameObject source);
    }

    /// <summary>Zırh ya da kalkan sayılan hasar süzgeci: zırhı yoksayan vuruşlar (Kristal Kılıç) bunu atlar.</summary>
    public interface IArmorFilter : IIncomingDamageFilter
    {
    }

    public interface IIncomingDamageFilter
    {
        DamageInfo Filter(DamageInfo hit);
    }

    /// <summary>
    /// Saldıranın vuruşunun hasarını hedefe ulaşmadan değiştirebilen bileşenler (ör. Gümüş Kılıç'ın tam canlıya ek hasarı).
    /// </summary>
    public interface IOutgoingDamageModifier
    {
        int ModifyOutgoing(Health target, int damage);
    }

    /// <summary>
    /// Oyuncu ve düşmanların ortak can bileşeni: hasar, kısa dokunulmazlık, savrulma ve ölüm.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private Faction faction = Faction.Enemy;
        [SerializeField] private float invulnerabilityAfterHit = 0.2f;
        [SerializeField] private float knockbackDuration = 0.15f;

        private HealthPool pool;
        private float invulnerableUntil = float.NegativeInfinity;

        /// <summary>
        /// Oyuncunun vuruş sonrası dokunulmazlığı vuran başına (SHA-196): aynı düşman invulnerabilityAfterHit içinde yeniden
        /// vuramaz, ama kuşatan başka düşmanların darbeleri de iner. Önceden tek bir darbe herkesi susturuyordu, düşmanlar
        /// sırayla vuruyor gibiydi. Kaynaksız hasar (tuzak) ve verilen dokunulmazlık (takla) eskisi gibi her şeyi tutar.
        /// </summary>
        private readonly System.Collections.Generic.Dictionary<GameObject, float> hitBy =
            new System.Collections.Generic.Dictionary<GameObject, float>();
        private static readonly System.Collections.Generic.List<GameObject> Expired = new System.Collections.Generic.List<GameObject>();

        private bool PerSource(DamageInfo hit) => faction == Faction.Player && hit.Source != null;

        private bool RecentlyHitBy(DamageInfo hit) =>
            PerSource(hit) && hitBy.TryGetValue(hit.Source, out var until) && Time.time < until;

        private void MarkHit(DamageInfo hit)
        {
            if (!PerSource(hit))
            {
                invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + invulnerabilityAfterHit);
                return;
            }
            if (hitBy.Count > 16)
            {
                Expired.Clear();
                foreach (var pair in hitBy)
                    if (pair.Key == null || Time.time >= pair.Value)
                        Expired.Add(pair.Key);
                foreach (var key in Expired)
                    hitBy.Remove(key);
            }
            hitBy[hit.Source] = Time.time + invulnerabilityAfterHit;
        }

        public event Action<DamageInfo, int> Damaged;
        public event Action<int, int> Changed;
        public event Action Died;
        /// <summary>Dokunulmazken gelen bir vuruş boşa gitti (ör. taklayla atlatıldı).</summary>
        public event Action<DamageInfo> Evaded;
        /// <summary>Herhangi bir Health hasar aldı (hasar yazıları gibi genel dinleyiciler için).</summary>
        public static event Action<Health, DamageInfo, int> AnyDamaged;
        /// <summary>Herhangi bir Health öldü (genel dinleyiciler için; ör. crafting malzemesi düşmesi).</summary>
        public static event Action<Health> AnyDied;

        private HealthPool Pool => pool ??= new HealthPool(maxHealth);

        public int Current => Pool.Current;
        public int Max => Pool.Max;
        public bool IsDead => Pool.IsDead;
        public Faction Faction => faction;
        public bool IsInvulnerable => Time.time < invulnerableUntil;

        /// <summary>Alınan her hasara (vuruş ve süreli) son olarak uygulanır (ör. Kristal takımında bosslara fazla hasar).</summary>
        public static Func<Health, int, int> IncomingAmplifier;

        private int Amplify(int amount) => IncomingAmplifier != null && amount > 0 ? IncomingAmplifier(this, amount) : amount;

        private float hazardImmuneUntil = float.NegativeInfinity;

        /// <summary>Tuzaklar ve çukurlar etkilemiyor mu (ör. Kadim takımı)?</summary>
        public bool IsHazardImmune => Time.time < hazardImmuneUntil;

        public void GrantHazardImmunity(float seconds) =>
            hazardImmuneUntil = Mathf.Max(hazardImmuneUntil, Time.time + Mathf.Max(0f, seconds));

        /// <summary>Kırılınca "öldürme" sayılır mı (öldürmeyle tetiklenen yükseltmeler)? Gizli duvar ve görünmez sandıkta hayır.</summary>
        public bool CountsAsKill { get; set; } = true;

        private SfxId hurtVoice = SfxId.None;
        private SfxId deathVoice = SfxId.None;

        /// <summary>Türün kendi sesleri (ör. goblin); None ise tarafın genel sesi.</summary>
        public void SetVoice(SfxId hurt, SfxId death)
        {
            hurtVoice = hurt;
            deathVoice = death;
        }

        /// <summary>Bu canlının hasar / ölüm sesi: türün sesi varsa o, yoksa tarafın genel sesi (DamageSound).</summary>
        public SfxId VoiceFor(DamageKind kind, bool died)
        {
            var sound = DamageSound(Faction, kind, died);
            if (sound == SfxId.EnemyDeath && deathVoice != SfxId.None)
                return deathVoice;
            if (sound == SfxId.EnemyHurt && hurtVoice != SfxId.None)
                return hurtVoice;
            return sound;
        }
        /// <summary>Vuruşla geri savrulmanın süresi (sn).</summary>
        public float KnockbackSeconds => knockbackDuration;

        /// <summary>Belirtilen süre boyunca hasar almaz (ör. yuvarlanma). Mevcut dokunulmazlığı kısaltmaz.</summary>
        public void GrantInvulnerability(float seconds) =>
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + Mathf.Max(0f, seconds));

        public void Configure(int max, Faction newFaction, float invulnerabilitySeconds)
        {
            maxHealth = Mathf.Max(1, max);
            faction = newFaction;
            invulnerabilityAfterHit = Mathf.Max(0f, invulnerabilitySeconds);
            pool = new HealthPool(maxHealth);
            Changed?.Invoke(Current, Max);
        }

        /// <summary>Azami canı değiştirir (yükseltmeler); artışta fark kadar iyileşir.</summary>
        public void SetMaxHealth(int max)
        {
            maxHealth = Mathf.Max(1, max);
            Pool.SetMax(maxHealth);
            Changed?.Invoke(Current, Max);
        }

        /// <summary>Gerçekte düşülen hasarı döner. Ölü veya dokunulmazsa 0.</summary>
        public int TakeDamage(DamageInfo hit)
        {
            if (IsDead)
                return 0;
            if (IsInvulnerable || RecentlyHitBy(hit) || Blind.Misses(hit))
            {
                if (hit.Amount > 0)
                    Evaded?.Invoke(hit);
                return 0;
            }

            hit = Resist(hit);
            foreach (var filter in GetComponents<IIncomingDamageFilter>())
            {
                if (hit.IgnoresArmor && filter is IArmorFilter)
                    continue;
                hit = filter.Filter(hit);
            }

            var amplified = Amplify(hit.Amount);
            // Telefonda oyuncu daha az hasar alır (SHA-136, MobileTuning; PC'de değişmez).
            if (faction == Faction.Player)
                amplified = Core.MobileTuning.PlayerDamage(amplified);
            if (amplified != hit.Amount)
                hit = hit.With(amplified, hit.Knockback);
            if (hit.Amount >= Current && GuardsDeath())
                hit = hit.With(0, hit.Knockback);
            var dealt = Pool.TakeDamage(hit.Amount);
            MarkHit(hit);
            return Report(hit, dealt);
        }

        /// <summary>
        /// Can feda etmek (ör. kan sunağı): tam amount kadar can düşer; zırh, lanet, hasar artışı ve dokunulmazlık
        /// işlemez. Asla öldürmez: amount canın tamamına yetiyorsa (en az 1 can kalmıyorsa) hiçbir şey olmaz, 0 döner.
        /// </summary>
        public int Sacrifice(int amount, GameObject source)
        {
            if (IsDead || amount <= 0 || amount >= Current)
                return 0;
            var hit = new DamageInfo(amount, Vector2.zero, 0f, source, false, DamageKind.Bleed);
            return Report(hit, Pool.TakeDamage(amount));
        }

        /// <summary>
        /// Süreli hasar (ör. kanama, zehir, yanma): vuruş sonrası dokunulmazlığa takılmaz ve dokunulmazlık vermez, savurmaz.
        /// Ölüyse 0.
        /// </summary>
        public int TakeDamageOverTime(int amount, GameObject source, DamageKind kind = DamageKind.Hit)
            => TakeDamageOverTime(amount, source, kind, DamageTypes.FromKind(kind));

        /// <summary>Süreli hasar, tipi teslim biçiminden farklı (ör. Su tipinde süreli hasar).</summary>
        public int TakeDamageOverTime(int amount, GameObject source, DamageKind kind, DamageType type)
        {
            if (IsDead)
                return 0;
            if (TryGetComponent(out DamageResistances resistances))
                amount = resistances.Resist(amount, type);
            foreach (var filter in GetComponents<IOverTimeDamageFilter>())
                amount = filter.FilterOverTime(amount, kind, source);
            var hit = new DamageInfo(Amplify(amount), Vector2.zero, 0f, source, false, kind, false, type);
            if (hit.Amount > 0 && hit.Amount >= Current && GuardsDeath())
                hit = hit.With(0, 0f);
            return Report(hit, Pool.TakeDamage(hit.Amount));
        }

        /// <summary>Tipine göre direnç / zayıflık (DamageResistances yoksa olduğu gibi).</summary>
        private DamageInfo Resist(DamageInfo hit)
        {
            if (hit.Amount <= 0 || !TryGetComponent(out DamageResistances resistances))
                return hit;
            var amount = resistances.Resist(hit.Amount, hit.Type, hit.IgnoresArmor);
            return amount != hit.Amount ? hit.With(amount, hit.Knockback) : hit;
        }

        /// <summary>Ölümcül hasarı bir guard karşıladı mı (hepsine sorulur)?</summary>
        private bool GuardsDeath()
        {
            var saved = false;
            foreach (var guard in GetComponents<ILethalDamageGuard>())
                saved |= guard.PreventDeath(this);
            return saved;
        }

        private int Report(DamageInfo hit, int dealt)
        {
            if (!IsDead && hit.Knockback > 0f && TryGetComponent(out Stagger stagger))
                stagger.Apply(hit.Direction * hit.Knockback, knockbackDuration);

            if (dealt > 0 && CountsAsKill)
                SfxPlayer.Play(VoiceFor(hit.Kind, IsDead), transform.position);
            Damaged?.Invoke(hit, dealt);
            AnyDamaged?.Invoke(this, hit, dealt);
            Changed?.Invoke(Current, Max);

            if (IsDead)
            {
                Died?.Invoke();
                AnyDied?.Invoke(this);
            }

            return dealt;
        }

        /// <summary>
        /// Hasar alınca çıkan ses: düşman inler / ölür, oyuncu darbe alır / ölüm çanı. Yanma tıkı alev cızırtısı; zehir
        /// ve kanama tıkları ses çıkarmaz. Süreli hasar öldürürse ölüm sesi çıkar.
        /// </summary>
        public static SfxId DamageSound(Faction faction, DamageKind kind, bool died)
        {
            if (died)
                return faction == Faction.Player ? SfxId.PlayerDeath : SfxId.EnemyDeath;
            if (kind == DamageKind.Burn)
                return SfxId.Burn;
            if (kind != DamageKind.Hit)
                return SfxId.None;
            return faction == Faction.Player ? SfxId.PlayerHurt : SfxId.EnemyHurt;
        }

        /// <summary>Dokunulmazlığa bakmadan anında öldürür (ör. çukura düşmek). Zaten ölüyse bir şey yapmaz.</summary>
        public void Kill()
        {
            if (IsDead)
                return;

            Pool.TakeDamage(Pool.Current);
            if (CountsAsKill)
                SfxPlayer.Play(VoiceFor(DamageKind.Hit, true), transform.position);
            Changed?.Invoke(Current, Max);
            Died?.Invoke();
            AnyDied?.Invoke(this);
        }

        /// <summary>Canlının iyileşmesi engelli mi (ör. Kutsal Kılıç yakınındaki ölümsüzler; oyuncunun eşyası ayarlar)?</summary>
        public static Func<Health, bool> HealBlocked;

        /// <summary>Bu ana kadar iyileşemez (büyücünün Zehir'i; su elitinin can yenilemesi dahil).</summary>
        public float HealBlockedUntil { get; private set; } = float.NegativeInfinity;

        public void BlockHealing(float seconds) => HealBlockedUntil = Mathf.Max(HealBlockedUntil, Time.time + Mathf.Max(0f, seconds));

        public int Heal(int amount)
        {
            if (Time.time < HealBlockedUntil || (HealBlocked != null && HealBlocked(this)))
                return 0;
            var healed = Pool.Heal(amount);
            if (healed > 0)
                Changed?.Invoke(Current, Max);
            return healed;
        }
    }
}
