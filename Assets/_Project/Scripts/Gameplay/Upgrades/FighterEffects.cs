using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Fighter yükseltmelerinin vuruş etkileri (değerler tier'dan gelir, PlayerUpgrades ayarlar):
    /// - Yapıya çarpma (Ağır Darbe): itilen düşman itilme yolunda bir duvara çarpıyorsa ek hasar alır.
    /// - Kanama (Kan Tutkusu): vurulan düşman kanar; Lifesteal kadarı (kanama hasarının oranı) oyuncuya can olarak döner.
    /// - Kombo atılması (Usta Savaşçı): art arda 3. saldırıda nişan yönüne ileri atılır.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class FighterEffects : MonoBehaviour
    {
        /// <summary>Kombo atılmasının süresi (sn); mesafe bu sürede alınır.</summary>
        public const float DashSeconds = 0.12f;

        private PlayerCombat combat;
        private PlayerMovement movement;
        private Health health;
        private float healCarry;

        public float WallSlamDamage { get; private set; }
        public float BleedSeconds { get; private set; }
        public int BleedMaxStacks { get; private set; }
        public int BleedDamage { get; private set; } = Bleeding.DefaultDamagePerStack;
        public float Lifesteal { get; private set; }
        public float ComboDashDistance { get; private set; }

        public void Configure(float wallSlamDamage, float bleedSeconds, int bleedMaxStacks, float lifesteal, float comboDash,
            int bleedDamage = Bleeding.DefaultDamagePerStack)
        {
            BleedDamage = Mathf.Max(0, bleedDamage);
            WallSlamDamage = Mathf.Max(0f, wallSlamDamage);
            BleedSeconds = Mathf.Max(0f, bleedSeconds);
            BleedMaxStacks = Mathf.Max(0, bleedMaxStacks);
            Lifesteal = Mathf.Clamp01(lifesteal);
            ComboDashDistance = Mathf.Max(0f, comboDash);
        }

        /// <summary>
        /// İtilen düşman duvara çarpar mı: itilme yolu (savrulma mesafesi + düşmanın yarıçapı) boyunca hareketsiz bir
        /// çarpıştırıcı (duvar) var mı?
        /// </summary>
        public static bool HitsWall(Health target, Vector2 direction, float knockback)
        {
            if (target == null || knockback <= 0f || direction.sqrMagnitude < 0.0001f)
                return false;
            var reach = StaggerMath.Distance(knockback, target.KnockbackSeconds);
            var own = target.GetComponent<Collider2D>();
            if (own != null)
                reach += Mathf.Max(own.bounds.extents.x, own.bounds.extents.y);
            foreach (var hit in Physics2D.RaycastAll(target.transform.position, direction.normalized, reach))
            {
                var collider = hit.collider;
                if (collider == null || collider.isTrigger || collider.transform.IsChildOf(target.transform))
                    continue;
                var body = collider.attachedRigidbody;
                if (body == null || body.bodyType == RigidbodyType2D.Static)
                    return true;
            }
            return false;
        }

        /// <summary>Kılıç vuruşu indi (PlayerCombat.HitLanded; testlerde elle çağrılabilir).</summary>
        public void OnHitLanded(Health target, Vector2 direction, float knockback, int dealt)
        {
            if (target == null || target.IsDead)
                return;
            if (WallSlamDamage > 0f && HitsWall(target, direction, knockback))
                target.TakeDamageOverTime(Mathf.RoundToInt(WallSlamDamage), gameObject);
            if (BleedSeconds > 0f && BleedMaxStacks > 0 && !target.IsDead)
            {
                if (!target.TryGetComponent(out Bleeding bleeding))
                    bleeding = target.gameObject.AddComponent<Bleeding>();
                bleeding.Bled -= OnBled;
                bleeding.Bled += OnBled;
                bleeding.Apply(BleedSeconds, BleedMaxStacks, gameObject, BleedDamage);
            }
        }

        /// <summary>Kanama hasarının Lifesteal oranı kadar iyileşir (küsuratlar biriktirilir).</summary>
        public void OnBled(int damage)
        {
            if (Lifesteal <= 0f || health == null)
                return;
            healCarry += damage * Lifesteal;
            var heal = Mathf.FloorToInt(healCarry);
            if (heal <= 0)
                return;
            healCarry -= heal;
            health.Heal(heal);
        }

        /// <summary>
        /// Saldırı yapıldı (PlayerCombat.Attacked): Kombo saldırısında hareket yönüne atılır. Dururken atılmaz (SHA-251:
        /// sabit dururken nişana fırlamak oyuncuyu düşmanların içine sokuyordu).
        /// </summary>
        public void OnAttacked(int streak)
        {
            if (ComboDashDistance <= 0f || !PlayerCombat.IsCombo(streak) || movement == null)
                return;
            if (movement.MoveInput.magnitude <= MovementMath.DefaultDeadZone)
                return;
            var direction = DashDirection(movement.MoveInput, combat.Aim);
            movement.Dash(direction * (ComboDashDistance / DashSeconds), DashSeconds);
        }

        /// <summary>Yürüme girişi varsa onun yönü, yoksa nişan yönü (birim vektör).</summary>
        public static Vector2 DashDirection(Vector2 moveInput, Vector2 aim) =>
            moveInput.magnitude > MovementMath.DefaultDeadZone ? moveInput.normalized : aim.normalized;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            combat.HitLanded += OnHitLanded;
            combat.Attacked += OnAttacked;
        }

        private void OnDisable()
        {
            combat.HitLanded -= OnHitLanded;
            combat.Attacked -= OnAttacked;
        }
    }
}
