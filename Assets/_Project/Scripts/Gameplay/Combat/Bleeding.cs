using System;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Kanama: her saniye kat başına hasar × kat (Kan Tutkusu'nun BleedDamage değeri; verilmezse DefaultDamagePerStack). Her yeni kanama süreyi yeniler ve katı (en fazla maxStacks)
    /// bir artırır; süre bitince kanama ve katlar sıfırlanır. Verdiği hasar Bled ile bildirilir (can çalma için).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Bleeding : MonoBehaviour
    {
        public const int DefaultDamagePerStack = 5;
        public const float TickSeconds = 1f;

        private Health health;
        private GameObject source;
        private float remaining;
        private float tickTimer;
        private int damagePerStack = DefaultDamagePerStack;

        public int Stacks { get; private set; }
        public int DamagePerStack => damagePerStack;
        public bool IsBleeding => Stacks > 0 && remaining > 0f;

        /// <summary>Kanamanın verdiği hasar (gerçekte düşülen).</summary>
        public event Action<int> Bled;

        /// <summary>Kanama uygular: süreyi seconds'a yeniler, katı maxStacks'e kadar bir artırır.</summary>
        public void Apply(float seconds, int maxStacks, GameObject from, int perStack = DefaultDamagePerStack)
        {
            seconds *= StatusDuration.Scale(this, StatusKind.OverTime);
            if (seconds <= 0f || maxStacks <= 0)
                return;
            if (!IsBleeding)
            {
                Stacks = 0;
                tickTimer = 0f;
            }
            Stacks = Mathf.Min(Stacks + 1, maxStacks);
            remaining = seconds;
            source = from;
            damagePerStack = Mathf.Max(0, perStack);
        }

        /// <summary>Zamanı ilerletir (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime)
        {
            if (!IsBleeding)
                return;
            if (health == null)
                health = GetComponent<Health>();

            var step = Mathf.Min(deltaTime, remaining);
            tickTimer += step;
            remaining -= step;
            while (tickTimer >= TickSeconds && Stacks > 0)
            {
                tickTimer -= TickSeconds;
                // Kanama savurmaz ve dokunulmazlık süresine takılmaz (kılıç vuruşlarını da engellemez).
                var dealt = health.TakeDamageOverTime(damagePerStack * Stacks, source, DamageKind.Bleed);
                if (dealt > 0)
                    Bled?.Invoke(dealt);
            }
            if (remaining <= 0f)
                Stacks = 0;
        }

        private void Awake() => health = GetComponent<Health>();

        private void Update() => Tick(Time.deltaTime);
    }
}
