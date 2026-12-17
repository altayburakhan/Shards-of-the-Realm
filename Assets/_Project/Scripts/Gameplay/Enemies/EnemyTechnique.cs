using System.Collections;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>Tapınak düşmanlarının kendine özgü hamlesi (SHA-282).</summary>
    public enum TechniqueKind
    {
        /// <summary>Kurbağa Adam: oyuncunun yerini işaretler, sıçrayıp topuzla üstüne iner (çevresine darbe).</summary>
        Leap,
        /// <summary>Kertenkele Mızrakçı: mızrağı önde, çizgi boyunca hızla atılır.</summary>
        Lunge,
        /// <summary>Spor Mantarı: şişip çevresine zehirli spor bulutu püskürtür.</summary>
        SporeBurst,
        /// <summary>Kertenkele Ciritçi: üç ciriti yelpaze gibi birden atar.</summary>
        FanVolley,
        /// <summary>Yosun Golemi: iki yumrukla yere vurur, çevresindekileri savurur.</summary>
        GroundSlam,
        /// <summary>Tapınak Arısı: iğnesi önde dalış yapar, oyuncunun içinden geçer.</summary>
        DiveSting,
        /// <summary>Yılan Rahibe: yaklaşanı tıslayan zehirli bir halkayla iter.</summary>
        SerpentHiss,
        /// <summary>Diken Sarmaşığı: her yöne diken saçar.</summary>
        ThornNova,
    }

    /// <summary>
    /// Düşmanın sıradan vuruşuna ek, kendi bekleme süresiyle gelen özel hamlesi (SHA-282). Kovalarken koşullar uyunca
    /// (mesafe, görüş, bekleme) başlar: önce yerde uyarı şekli (TelegraphShapes) belirip koyulaşır, düşman saldırı
    /// klibini oynatır; sonra hamle iner. Hamle sürerken EnemyController hareketi bu bileşene bırakır (Busy).
    /// Sersemletilince ya da ölünce yarıda kesilir. Hasarlar düşmanın o bölümdeki saldırı hasarından (AttackDamage).
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemyTechnique : MonoBehaviour
    {
        private const int TelegraphOrder = 2;
        private const float TelegraphMinAlpha = 0.12f;
        private const float TelegraphMaxAlpha = 0.5f;
        private static readonly Color TelegraphColor = new Color(1f, 0.15f, 0.1f, 1f);
        /// <summary>Zehirli hamlelerin uyarısı yeşil (spor, tıslama).</summary>
        private static readonly Color PoisonColor = new Color(0.45f, 1f, 0.3f, 1f);

        [SerializeField] private TechniqueKind kind;

        private EnemyController controller;
        private Rigidbody2D body;
        private Health health;
        private SpriteRenderer telegraph;
        private Coroutine running;
        private float readyAt;
        private readonly List<Health> hits = new List<Health>();
        private readonly HashSet<Health> struck = new HashSet<Health>();

        public TechniqueKind Kind => kind;

        /// <summary>Hamle sürüyor: hareket ve sıradan saldırı bekler.</summary>
        public bool Busy => running != null;

        public void Configure(TechniqueKind newKind) => kind = newKind;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            // İlk hamle fark edildikten biraz sonra: oyuncu düşmanı tanısın.
            readyAt = Time.time + Random.Range(1.2f, 2.4f);
        }

        private void OnDisable() => Cancel();

        // ---- Ayarlar (tür başına) ----

        private float Cooldown => kind switch
        {
            TechniqueKind.Leap => 5f,
            TechniqueKind.Lunge => 4.5f,
            TechniqueKind.SporeBurst => 6.5f,
            TechniqueKind.FanVolley => 5f,
            TechniqueKind.GroundSlam => 6f,
            TechniqueKind.DiveSting => 3.8f,
            TechniqueKind.SerpentHiss => 5f,
            _ => 6f,
        };

        private bool InReach(float distance) => kind switch
        {
            TechniqueKind.Leap => distance >= 1.6f && distance <= 4.5f,
            TechniqueKind.Lunge => distance >= 1.2f && distance <= 3.2f,
            TechniqueKind.SporeBurst => distance <= 2f,
            TechniqueKind.FanVolley => distance <= controller.Definition.attackRange,
            TechniqueKind.GroundSlam => distance <= 1.7f,
            TechniqueKind.DiveSting => distance >= 1f && distance <= 3.5f,
            TechniqueKind.SerpentHiss => distance <= 1.7f,
            _ => distance <= controller.Definition.attackRange,
        };

        /// <summary>Hamlenin hasar temeli: tanımın techniqueDamage'ı (bölümle büyür), yoksa saldırı hasarı.</summary>
        private int TechniqueDamage =>
            controller.Definition != null && controller.Definition.techniqueDamage > 0
                ? controller.Definition.techniqueDamage
                : controller.AttackDamage;

        /// <summary>Hazırlık süresi (telefonda düşman hazırlık çarpanıyla uzar).</summary>
        private float Windup(float seconds) => seconds * Core.MobileTuning.EnemyWindup;

        // ---- Başlatma ----

        /// <summary>
        /// Kovalarken her adımda çağrılır: koşullar uyuyorsa hamleyi başlatır (true). toTarget: hedefe vektör.
        /// </summary>
        public bool TryBegin(Transform target, Vector2 toTarget, float distance)
        {
            if (Busy || target == null || Time.time < readyAt || !InReach(distance) || controller.IsDisarmed)
                return false;
            if (!controller.HasLineTo(toTarget))
                return false;
            readyAt = Time.time + Cooldown * Random.Range(0.85f, 1.15f);
            var direction = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : controller.Facing;
            running = StartCoroutine(Run(target, direction, (Vector2)target.position));
            return true;
        }

        /// <summary>Sersemleme, ölüm: hamle yarıda kalır.</summary>
        public void Cancel()
        {
            if (running != null)
                StopCoroutine(running);
            running = null;
            HideTelegraph();
            if (body != null)
                body.linearVelocity = Vector2.zero;
            if (controller != null)
                controller.SetLift(0f);
        }

        private IEnumerator Run(Transform target, Vector2 direction, Vector2 aim)
        {
            body.linearVelocity = Vector2.zero;
            switch (kind)
            {
                case TechniqueKind.Leap:
                    yield return Leap(aim);
                    break;
                case TechniqueKind.Lunge:
                    yield return Dash(direction, 3.4f, 11f, 0.5f, 0.45f, 1.2f, false);
                    break;
                case TechniqueKind.DiveSting:
                    yield return Dash(direction, 3.6f, 13f, 0.38f, 0.32f, 1f, true);
                    break;
                case TechniqueKind.SporeBurst:
                    yield return SporeBurst();
                    break;
                case TechniqueKind.FanVolley:
                    yield return FanVolley(direction);
                    break;
                case TechniqueKind.GroundSlam:
                    yield return Burst(1.7f, Windup(0.8f), 1.4f, 9f, TelegraphColor, SfxId.BossSlam, 0.25f, false);
                    break;
                case TechniqueKind.SerpentHiss:
                    yield return Burst(1.6f, Windup(0.45f), 0.5f, 12f, PoisonColor, SfxId.VineLash, 0f, true);
                    break;
                case TechniqueKind.ThornNova:
                    yield return ThornNova();
                    break;
            }
            HideTelegraph();
            body.linearVelocity = Vector2.zero;
            // Hamleden sonra kısa bir toparlanma: hemen vuruşa geçmesin.
            yield return new WaitForSeconds(0.35f);
            running = null;
        }

        // ---- Hamleler ----

        /// <summary>Hedefin yeri işaretlenir; düşman çömelir, kavisle sıçrar, iner: çevresine darbe.</summary>
        private IEnumerator Leap(Vector2 aim)
        {
            const float radius = 1.15f;
            var from = body.position;
            var to = aim;
            var direction = (to - from).sqrMagnitude > 0.0001f ? (to - from).normalized : controller.Facing;
            var windup = Windup(0.6f);
            ShowCircle(to, radius, TelegraphColor);
            controller.PlayAttack(direction, windup + 0.45f);
            SfxPlayer.Play(SfxId.BossTelegraph, from, 0.5f);
            yield return Telegraph(windup, TelegraphColor);

            const float flight = 0.45f;
            var start = Time.time;
            var distance = Vector2.Distance(from, to);
            var speed = distance / flight;
            while (Time.time - start < flight)
            {
                var t = (Time.time - start) / flight;
                body.linearVelocity = direction * speed;
                controller.SetLift(Mathf.Sin(t * Mathf.PI) * 0.9f);
                yield return new WaitForFixedUpdate();
            }
            body.linearVelocity = Vector2.zero;
            controller.SetLift(0f);
            HideTelegraph();
            SfxPlayer.Play(SfxId.BossSlam, body.position, 0.7f);
            StrikeCircle(body.position, radius, 1.3f, 8f, false);
        }

        /// <summary>Önündeki çizgi işaretlenir; sonra o çizgide hızla atılır, değdiği her hedefe bir kez vurur.</summary>
        private IEnumerator Dash(Vector2 direction, float length, float speed, float windupSeconds, float hitRadius,
            float damageScale, bool poison)
        {
            var windup = Windup(windupSeconds);
            ShowLine(body.position, direction, length, hitRadius * 2f, TelegraphColor);
            controller.PlayAttack(direction, windup);
            yield return Telegraph(windup, TelegraphColor);
            HideTelegraph();
            SfxPlayer.Play(SfxId.EnemySwing, body.position);

            struck.Clear();
            var travelled = 0f;
            var last = body.position;
            while (travelled < length)
            {
                body.linearVelocity = direction * speed;
                yield return new WaitForFixedUpdate();
                var moved = Vector2.Distance(last, body.position);
                last = body.position;
                travelled += moved;
                HitAround(body.position, hitRadius + 0.2f, damageScale, 6f, direction, poison);
                // Duvara çarptı: durur.
                if (moved < speed * Time.fixedDeltaTime * 0.25f)
                    break;
            }
            body.linearVelocity = Vector2.zero;
        }

        /// <summary>Mantar şişer (yeşil halka), sonra yerinde zehirli spor bulutu bırakır; halkadakiler hemen zehirlenir.</summary>
        private IEnumerator SporeBurst()
        {
            var windup = Windup(0.7f);
            ShowCircle(body.position, SporeCloud.Radius, PoisonColor);
            controller.PlayAttack(controller.Facing, windup);
            yield return Telegraph(windup, PoisonColor, swell: true);
            HideTelegraph();
            SfxPlayer.Play(SfxId.VineLash, body.position, 0.8f);
            var tick = Mathf.Max(1, Mathf.RoundToInt(TechniqueDamage * EnemySporeCloud.TickDamageFraction));
            var spores = GetComponent<EnemySporeCloud>();
            SporeCloud.Spawn(body.position, tick, gameObject, spores != null ? spores.PuffFrames : null,
                spores != null ? spores.EffectMaterial : null);
            StrikeCircle(body.position, SporeCloud.Radius, 0.5f, 3f, true);
        }

        /// <summary>Üç ince çizgi yelpaze gibi belirir; üç cirit birden uçar.</summary>
        private IEnumerator FanVolley(Vector2 direction)
        {
            var windup = Windup(0.65f);
            var spread = 20f;
            controller.PlayAttack(direction, windup);
            ShowLine(body.position, direction, controller.Definition.attackRange, 0.18f, TelegraphColor);
            yield return Telegraph(windup, TelegraphColor);
            HideTelegraph();
            for (var i = -1; i <= 1; i++)
                controller.ShootProjectile(Rotate(direction, spread * i), 0.85f);
        }

        /// <summary>Sarmaşık titrer (halka), sonra sekiz yöne diken saçar.</summary>
        private IEnumerator ThornNova()
        {
            var windup = Windup(0.7f);
            ShowCircle(body.position, 1.2f, TelegraphColor);
            controller.PlayAttack(controller.Facing, windup);
            yield return Telegraph(windup, TelegraphColor, swell: true);
            HideTelegraph();
            const int count = 8;
            var offset = Random.Range(0f, 45f);
            for (var i = 0; i < count; i++)
                controller.ShootProjectile(Rotate(Vector2.right, offset + i * 360f / count), 0.7f);
        }

        /// <summary>Çevresine halka uyarısı, sonra darbe: radius içindekiler hasar ve itme alır (poison: zehirler).</summary>
        private IEnumerator Burst(float radius, float windup, float damageScale, float knockback, Color color, SfxId sound,
            float shake, bool poison)
        {
            ShowCircle(body.position, radius, color);
            controller.PlayAttack(controller.Facing, windup);
            yield return Telegraph(windup, color, swell: true);
            HideTelegraph();
            SfxPlayer.Play(sound, body.position);
            StrikeCircle(body.position, radius, damageScale, knockback, poison);
            if (shake > 0f && TryGetComponent(out BossEffects effects))
                effects.Shake(shake);
        }

        // ---- Vuruş ----

        private void StrikeCircle(Vector2 center, float radius, float damageScale, float knockback, bool poison)
        {
            struck.Clear();
            HitAround(center, radius, damageScale, knockback, Vector2.zero, poison);
        }

        /// <summary>center çevresindeki hedeflere (bu hamlede vurulmamışsa) vurur; yön verilmezse merkezden dışarı iter.</summary>
        private void HitAround(Vector2 center, float radius, float damageScale, float knockback, Vector2 direction, bool poison)
        {
            MeleeHitScanner.FindTargets(center, Vector2.right, radius, 360f, controller.HostileFaction, hits);
            var damage = Mathf.Max(1, Mathf.RoundToInt(TechniqueDamage * damageScale));
            foreach (var target in hits)
            {
                if (!struck.Add(target))
                    continue;
                var push = direction.sqrMagnitude > 0f ? direction : ((Vector2)target.transform.position - center).normalized;
                if (push.sqrMagnitude < 0.0001f)
                    push = controller.Facing;
                var blocked = target.TryGetComponent(out PlayerCombat guard) && guard.Blocks(push);
                var dealt = target.TakeDamage(new DamageInfo(damage, push, knockback, gameObject).WithType(controller.AttackType));
                if (dealt <= 0 || blocked)
                    continue;
                controller.ApplyHitEffects(target);
                if (poison && !target.IsDead)
                {
                    if (!target.TryGetComponent(out Poison venom))
                        venom = target.gameObject.AddComponent<Poison>();
                    venom.Apply(2.5f, Mathf.Max(1, damage / 4), 0.5f, gameObject);
                }
            }
        }

        // ---- Uyarı şekli ----

        private void EnsureTelegraph()
        {
            if (telegraph != null)
                return;
            var go = new GameObject("TechniqueTelegraph");
            telegraph = go.AddComponent<SpriteRenderer>();
            telegraph.sortingOrder = TelegraphOrder;
            telegraph.enabled = false;
        }

        private void ShowCircle(Vector2 center, float radius, Color color)
        {
            EnsureTelegraph();
            telegraph.sprite = TelegraphShapes.Circle;
            var t = telegraph.transform;
            t.position = center;
            t.rotation = Quaternion.identity;
            t.localScale = Vector3.one * radius * 2f;
            telegraph.color = WithAlpha(color, TelegraphMinAlpha);
            telegraph.enabled = true;
        }

        private void ShowLine(Vector2 from, Vector2 direction, float length, float width, Color color)
        {
            EnsureTelegraph();
            telegraph.sprite = TelegraphShapes.Line;
            var t = telegraph.transform;
            t.position = from;
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            t.localScale = new Vector3(length, width, 1f);
            telegraph.color = WithAlpha(color, TelegraphMinAlpha);
            telegraph.enabled = true;
        }

        /// <summary>Uyarı süre boyunca koyulaşır (swell: halka düşmanla birlikte durur ve hafifçe büyür).</summary>
        private IEnumerator Telegraph(float seconds, Color color, bool swell = false)
        {
            var start = Time.time;
            var baseScale = telegraph != null ? telegraph.transform.localScale : Vector3.one;
            while (Time.time - start < seconds)
            {
                var progress = Mathf.Clamp01((Time.time - start) / Mathf.Max(0.01f, seconds));
                if (telegraph != null)
                {
                    telegraph.color = WithAlpha(color, Mathf.Lerp(TelegraphMinAlpha, TelegraphMaxAlpha, progress));
                    if (swell)
                    {
                        telegraph.transform.position = body.position;
                        telegraph.transform.localScale = baseScale * Mathf.Lerp(0.85f, 1f, progress);
                    }
                }
                body.linearVelocity = Vector2.zero;
                yield return null;
            }
        }

        private void HideTelegraph()
        {
            if (telegraph != null)
                telegraph.enabled = false;
        }

        private void OnDestroy()
        {
            if (telegraph != null)
                Destroy(telegraph.gameObject);
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            var r = degrees * Mathf.Deg2Rad;
            var c = Mathf.Cos(r);
            var s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
