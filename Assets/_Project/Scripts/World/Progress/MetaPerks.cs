using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Kamp ağacının kesişim gelişimleri (üçüncü sıra), oyuncunun üstünde; değerleri MetaProgression yazar, 0 kapalıdır.
    /// Son Nefes: bölüm başına bir ölümcül vuruşu savuşturur. İkinci Rüzgâr: can %25'in altına inince bölüm başına bir kez
    /// 3 sn'de azami canın SecondWind oranı kadar iyileşir. Kan Emici: kombo vuruşu hasarının oranı kadar can. Şok Dalgası:
    /// kombo ileri, duvardan geçen bir dalga yollar. Şanslı Kaçış: taklayla düşman vuruşu
    /// atlatılınca, takla bitiminden LuckyEscapeSeconds sonrasına dek öldürülen düşman altın düşürür (tuzaklar açmaz). Gölge Adım: takla
    /// bitince kısa süre ilk vuruş kesin kritik. Patlayan Takla: takla bitince çevreye hasar. (Gizli Bilgi ve Kâhin harita
    /// ve run'da.) SHA-180: Altın Mıknatısı (çekilen para can yeniler, alanı GoldPickup.MagnetBonus), Dikenli Zırh
    /// (yakından vurana vuruşun oranı), Yanık İz (kombo vuruşu yakar). DungeonRun her bölüm başında ResetRoom çağırır.
    /// </summary>
    public class MetaPerks : MonoBehaviour, ILethalDamageGuard
    {
        public const float SecondWindThreshold = MetaUpgradeDefinition.SecondWindThreshold;
        public const float SecondWindSeconds = MetaUpgradeDefinition.SecondWindSeconds;
        public const float SecondWindTick = 0.5f;
        public const float ShockwaveLength = 5f;
        public const float ShockwaveWidth = 1.2f;
        public const float BlastRadius = 1.6f;
        public static readonly ulong PerkStream = SeedHash.FromString("meta-perks");
        public static readonly Color ShockwaveColor = new Color(0.55f, 0.9f, 1f, 0.85f);
        /// <summary>Şok Dalgası'nın kareleri (PixelLab "Combo Shockwave"; Tools/equipment_fx/import_vfx.py ile).</summary>
        public const string ShockwaveFramesPath = "Effects/ComboShockwave";
        /// <summary>Dalganın uçuş hızı (birim/sn): ShockwaveLength'i bu hızla geçer.</summary>
        public const float ShockwaveSpeed = 12f;
        public static readonly Color BlastColor = new Color(1f, 0.6f, 0.25f, 0.85f);

        /// <summary>Gizli Bilgi açık mı (harita ve gizli duvarlar okur).</summary>
        public static bool SecretSenseActive { get; set; }

        public bool LastBreath { get; set; }
        /// <summary>Büyücü (SHA-90): Son Nefes savuşturunca yerinde büyü tekrarlayan Yankı hayaleti kalır.</summary>
        public bool EchoEscape { get; set; }
        public float SecondWind { get; set; }
        public float ComboLifesteal { get; set; }
        public float ComboShockwave { get; set; }
        public int DodgeGold { get; set; }
        public float DodgeCritSeconds { get; set; }
        public int DodgeBlast { get; set; }
        /// <summary>Altın Mıknatısı: çekilen her para bu kadar can yeniler.</summary>
        public int GoldMagnetHeal { get; set; }
        /// <summary>Dikenli Zırh: yakından vuran düşmana kılıç hasarının bu oranı.</summary>
        public float Thorns { get; set; }
        /// <summary>Yanık İz: kombo vuruşunun yanması, saniyede kılıç hasarının bu oranı.</summary>
        public float ComboBurn { get; set; }

        public bool LastBreathUsed { get; private set; }
        public bool SecondWindUsed { get; private set; }

        private Health health;
        private PlayerCombat combat;
        private PlayerDodge dodge;
        private float healLeft;
        private float healPerTick;
        private float nextHealAt = -1f;
        private float critAt = -1f;
        private float blastAt = -1f;
        private float luckyUntil = -1f;
        private int luckyKills;

        private void Awake()
        {
            health = GetComponent<Health>();
            combat = GetComponent<PlayerCombat>();
            dodge = GetComponent<PlayerDodge>();
        }

        private void OnEnable()
        {
            if (health == null)
                Awake();
            if (health != null)
            {
                health.Changed += OnHealthChanged;
                health.Evaded += OnEvaded;
            }
            Health.AnyDamaged += OnAnyDamaged;
            GoldPickup.AnyPulled += OnCoinPulled;
            if (combat != null)
            {
                combat.HitLanded += OnHitLanded;
                combat.Attacked += OnAttacked;
            }
            if (dodge != null)
                dodge.Dodged += OnDodged;
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.Changed -= OnHealthChanged;
                health.Evaded -= OnEvaded;
            }
            Health.AnyDamaged -= OnAnyDamaged;
            GoldPickup.AnyPulled -= OnCoinPulled;
            if (combat != null)
            {
                combat.HitLanded -= OnHitLanded;
                combat.Attacked -= OnAttacked;
            }
            if (dodge != null)
                dodge.Dodged -= OnDodged;
        }

        /// <summary>Yeni bölüm: bölüm başına bir kezlik etkiler yeniden hazır.</summary>
        public void ResetRoom()
        {
            LastBreathUsed = false;
            SecondWindUsed = false;
        }

        // ---- Son Nefes ----
        public bool PreventDeath(Health target)
        {
            if (!LastBreath || LastBreathUsed)
                return false;
            LastBreathUsed = true;
            SfxPlayer.Play(SfxId.SecretReveal, transform.position);
            if (EchoEscape && TryGetComponent(out MageEcho echo))
                echo.SpawnGhost(transform.position);
            return true;
        }

        // ---- İkinci Rüzgâr ----
        private void OnHealthChanged(int current, int max)
        {
            if (SecondWind <= 0f || SecondWindUsed || current <= 0 || current >= max * SecondWindThreshold)
                return;
            SecondWindUsed = true;
            // Büyücü (Kristal Koza): Mana Kalkanı da hemen dolar.
            if (TryGetComponent(out MageWard ward))
                ward.Refill();
            healLeft = max * SecondWind;
            healPerTick = healLeft / (SecondWindSeconds / SecondWindTick);
            nextHealAt = Time.time;
        }

        /// <summary>İkinci Rüzgâr'ın iyileşmesi ve takla sonrası etkiler (testlerde elle).</summary>
        public void Tick(float now)
        {
            if (nextHealAt >= 0f && now >= nextHealAt && health != null)
            {
                var amount = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(healPerTick, healLeft)));
                health.Heal(amount);
                healLeft -= amount;
                nextHealAt = healLeft > 0.5f ? now + SecondWindTick : -1f;
            }
            // Takla bitince DodgeCritSeconds boyunca ilk vuruş kesin kritik (süre dolunca yalnızca bu pencere kapanır).
            if (critAt >= 0f && now >= critAt && combat != null)
            {
                combat.CritWindowEnd = now + DodgeCritSeconds;
                critAt = -1f;
            }
            if (blastAt >= 0f && now >= blastAt)
            {
                blastAt = -1f;
                Blast();
            }
        }

        private void Update() => Tick(Time.time);

        // ---- Kan Emici ve Yanık İz ----
        private void OnHitLanded(Health target, Vector2 direction, float knockback, int dealt)
        {
            if (ComboBurn > 0f && combat != null && target != null && PlayerCombat.IsCombo(combat.AttackStreak))
                Burn.Ignite(target, MetaUpgradeDefinition.ComboBurnSeconds,
                    Mathf.Max(1, Mathf.RoundToInt(combat.AttackDamage * ComboBurn)), gameObject);
            if (ComboLifesteal <= 0f || dealt <= 0 || combat == null || !PlayerCombat.IsCombo(combat.AttackStreak) ||
                health == null)
                return;
            health.Heal(Mathf.Max(1, Mathf.RoundToInt(dealt * ComboLifesteal)));
        }

        // ---- Şok Dalgası ----
        private void OnAttacked(int streak)
        {
            if (ComboShockwave <= 0f || combat == null || !PlayerCombat.IsCombo(streak))
                return;
            var damage = Mathf.Max(1, Mathf.RoundToInt(combat.AttackDamage * ComboShockwave));
            Shockwave(combat.Aim, damage);
        }

        /// <summary>İleri, duvarlardan geçen dalga: yolundaki düşmanlara hasar. Vurulan sayısı.</summary>
        public int Shockwave(Vector2 aim, int damage)
        {
            var direction = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
            var center = (Vector2)transform.position + direction * (ShockwaveLength / 2f);
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var hits = HitEnemies(Physics2D.OverlapBoxAll(center, new Vector2(ShockwaveLength, ShockwaveWidth), angle),
                damage, direction);
            if (!PlayShockwave(direction, angle))
                Flash(center, new Vector2(ShockwaveLength, ShockwaveWidth * 0.6f), angle, ShockwaveColor);
            return hits;
        }

        private static Sprite[] shockwaveFrames;

        /// <summary>Şok Dalgası'nın kareleri, ad sırasıyla (combowave_0, _1 ... _13); yoksa boş.</summary>
        public static Sprite[] ShockwaveFrames
        {
            get
            {
                if (shockwaveFrames == null)
                {
                    var loaded = Resources.LoadAll<Sprite>(ShockwaveFramesPath);
                    System.Array.Sort(loaded, (a, b) => FrameIndex(a.name).CompareTo(FrameIndex(b.name)));
                    shockwaveFrames = loaded;
                }
                return shockwaveFrames;
            }
        }

        private static int FrameIndex(string name)
        {
            var underscore = name.LastIndexOf('_');
            return underscore >= 0 && int.TryParse(name.Substring(underscore + 1), out var index) ? index : 0;
        }

        /// <summary>Enerji hilali oyuncudan bakış yönüne uçar; kareleri dalganın süresine sığdırır.</summary>
        private bool PlayShockwave(Vector2 direction, float angle)
        {
            var frames = ShockwaveFrames;
            if (!Application.isPlaying || frames.Length == 0)
                return false;
            var seconds = ShockwaveLength / ShockwaveSpeed;
            var holder = new GameObject("ComboShockwave");
            holder.transform.SetPositionAndRotation(transform.position, Quaternion.Euler(0f, 0f, angle));
            var material = TryGetComponent(out EquipmentEffects effects) ? effects.EffectMaterial : null;
            var wave = EffectFlipbook.Play(frames, holder.transform.position, angle, frames.Length / seconds, material,
                EquipmentVfx.SortingOrder);
            if (wave == null)
            {
                Destroy(holder);
                return false;
            }
            wave.transform.SetParent(holder.transform, true);
            EffectMover.Launch(holder, direction * ShockwaveSpeed, seconds);
            return true;
        }

        // ---- Şanslı Kaçış ----
        // Altını vuruşu atlatmak değil, ardından gelen öldürme verir: düşman sayısı sınırlı olduğu için kasılamaz.
        private void OnEvaded(DamageInfo hit)
        {
            if (DodgeGold <= 0 || dodge == null || !dodge.IsDodging || !IsEnemyHit(hit))
                return;
            luckyUntil = Mathf.Max(luckyUntil, dodge.EndsAt + MetaUpgradeDefinition.LuckyEscapeSeconds);
        }

        /// <summary>Vuruş bir düşmandan mı (tuzak, diken ve çukur gibi tehlikeler sayılmaz)?</summary>
        public static bool IsEnemyHit(DamageInfo hit) =>
            hit.Source != null && hit.Source.GetComponentInParent<IHazardZone>() == null;

        // ---- Altın Mıknatısı ----
        private void OnCoinPulled(int value)
        {
            if (GoldMagnetHeal > 0 && health != null && !health.IsDead)
                health.Heal(GoldMagnetHeal);
        }

        // ---- Dikenli Zırh ----
        /// <summary>Oyuncuya yakından vuran düşman (mermi ve tuzak değil) kılıç hasarının Thorns oranı kadar hasar alır. Verilen hasar.</summary>
        public int ReflectThorns(DamageInfo hit)
        {
            if (Thorns <= 0f || hit.Amount <= 0 || combat == null || !IsEnemyHit(hit))
                return 0;
            var attacker = hit.Source.GetComponentInParent<Health>();
            if (attacker == null || attacker == health || attacker.IsDead || attacker.Faction != Faction.Enemy)
                return 0;
            var push = ((Vector2)(attacker.transform.position - transform.position)).normalized;
            return attacker.TakeDamage(new DamageInfo(Mathf.Max(1, Mathf.RoundToInt(combat.AttackDamage * Thorns)), push, 0f, gameObject));
        }

        private void OnAnyDamaged(Health target, DamageInfo hit, int dealt)
        {
            if (target == health && dealt > 0)
                ReflectThorns(hit);
            if (DodgeGold <= 0 || Time.time > luckyUntil || dealt <= 0 || !target.IsDead ||
                target.Faction != Faction.Enemy || !target.CountsAsKill)
                return;
            var director = FindFirstObjectByType<SpawnDirector>();
            if (director != null)
                director.DropGold(DodgeGold, target.transform.position,
                    SeedHash.Combine(PerkStream, (ulong)++luckyKills), GoldSource.Enemy);
        }

        // ---- Gölge Adım ve Patlayan Takla ----
        private void OnDodged(Vector2 direction, float duration)
        {
            if (DodgeCritSeconds > 0f)
                critAt = Time.time + duration;
            if (DodgeBlast > 0)
                blastAt = Time.time + duration;
        }

        /// <summary>Çevredeki düşmanlara DodgeBlast hasarı. Vurulan sayısı.</summary>
        public int Blast()
        {
            var center = (Vector2)transform.position;
            var hits = HitEnemies(Physics2D.OverlapCircleAll(center, BlastRadius), DodgeBlast, Vector2.zero);
            Flash(center, Vector2.one * BlastRadius * 2f, 0f, BlastColor);
            SfxPlayer.Play(SfxId.Breakable, center);
            return hits;
        }

        private int HitEnemies(Collider2D[] colliders, int damage, Vector2 direction)
        {
            var hit = 0;
            var done = new System.Collections.Generic.HashSet<Health>();
            foreach (var collider in colliders)
            {
                var target = collider.GetComponentInParent<Health>();
                if (target == null || target == health || target.IsDead || target.Faction != Faction.Enemy || !done.Add(target))
                    continue;
                var push = direction.sqrMagnitude > 0f ? direction : ((Vector2)(target.transform.position - transform.position)).normalized;
                if (target.TakeDamage(new DamageInfo(damage, push, 2f, gameObject)) > 0)
                    hit++;
            }
            return hit;
        }

        private static Sprite flashSprite;

        /// <summary>Kısa süre sönen renkli bir leke (dalga ya da patlama görünsün).</summary>
        private void Flash(Vector2 center, Vector2 size, float angle, Color color)
        {
            if (!Application.isPlaying)
                return;
            if (flashSprite == null)
            {
                var texture = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                flashSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                flashSprite.hideFlags = HideFlags.DontSave;
            }
            var go = new GameObject("PerkFlash");
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, angle));
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = flashSprite;
            renderer.color = color;
            renderer.sortingOrder = 6;
            go.AddComponent<FadeOut>().Begin(renderer, 0.25f);
        }

        /// <summary>Lekeyi söndürüp yok eder.</summary>
        private class FadeOut : MonoBehaviour
        {
            private SpriteRenderer target;
            private float start;
            private float seconds;
            private Color color;

            public void Begin(SpriteRenderer renderer, float duration)
            {
                target = renderer;
                seconds = duration;
                start = Time.time;
                color = renderer.color;
            }

            private void Update()
            {
                var t = (Time.time - start) / seconds;
                if (t >= 1f)
                {
                    Destroy(gameObject);
                    return;
                }
                target.color = new Color(color.r, color.g, color.b, color.a * (1f - t));
            }
        }
    }
}
