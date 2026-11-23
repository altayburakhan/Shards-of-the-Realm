using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Ayak tozu (SHA-106): koşmaya başlarken, sert dönüşte, takla başı ve sonunda küçük toz bulutu; koşarken her adımda
    /// bir iki zerre. Kare pikseller, zemin renginde, yere sürtünür gibi yavaşlayıp söner. Hareketin ağırlığını
    /// hissettirir. PlayerMovement çalışma anında ekler; prefab gerekmez.
    /// </summary>
    public class FootDust : MonoBehaviour
    {
        public const float PixelsPerUnit = 16f;
        public const int StartPuffs = 4;
        public const int TurnPuffs = 3;
        public const int DashPuffs = 6;
        public const int LandPuffs = 4;
        /// <summary>Bu açıdan sert dönüş toz kaldırır (derece).</summary>
        public const float TurnAngle = 100f;
        /// <summary>Bundan hızlıyken koşuyor sayılır.</summary>
        public const float RunSpeed = 1.2f;

        private static readonly Color DustColor = new Color(0.72f, 0.66f, 0.58f, 0.5f);

        private PlayerMovement movement;
        private Rigidbody2D body;
        private Collider2D feetCollider;
        private SpriteRenderer sprite;
        private ParticleSystem system;
        private bool wasRunning;
        private bool wasDashing;
        private Vector2 lastDirection;
        private float stepCarry;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            body = GetComponent<Rigidbody2D>();
            feetCollider = GetComponent<Collider2D>();
            sprite = movement != null ? movement.Sprite : GetComponentInChildren<SpriteRenderer>();
        }

        private Vector2 Feet
        {
            get
            {
                if (feetCollider != null && !feetCollider.isTrigger)
                {
                    var bounds = feetCollider.bounds;
                    return new Vector2(bounds.center.x, bounds.min.y);
                }
                return transform.position;
            }
        }

        private void Update()
        {
            if (body == null || Time.deltaTime <= 0f)
                return;
            var velocity = body.linearVelocity;
            var speed = velocity.magnitude;
            var running = speed > RunSpeed;
            var dashing = movement != null && movement.IsDashing;
            var direction = running ? velocity / speed : lastDirection;

            if (dashing && !wasDashing)
                Puff(DashPuffs, direction, 1.4f);
            else if (!dashing && wasDashing)
                Puff(LandPuffs, direction, 0.9f);
            else if (!dashing && running && !wasRunning)
                Puff(StartPuffs, direction, 1f);
            else if (!dashing && running && wasRunning && lastDirection.sqrMagnitude > 0f &&
                     Vector2.Angle(lastDirection, direction) > TurnAngle)
                Puff(TurnPuffs, direction, 1f);

            // Koşarken adım başına bir iki zerre.
            if (running && !dashing)
            {
                stepCarry += speed * Time.deltaTime;
                if (stepCarry >= PlayerMovement.StepDistance)
                {
                    stepCarry -= PlayerMovement.StepDistance;
                    Puff(Random.value < 0.5f ? 1 : 2, direction, 0.6f);
                }
            }
            else
            {
                stepCarry = PlayerMovement.StepDistance * 0.5f;
            }

            wasRunning = running;
            wasDashing = dashing;
            if (running)
                lastDirection = direction;
        }

        /// <summary>Ayak hizasında, gidiş yönünün tersine yelpaze gibi dağılan toz.</summary>
        private void Puff(int count, Vector2 direction, float strength)
        {
            EnsureSystem();
            var back = direction.sqrMagnitude > 0.0001f ? -direction.normalized : Vector2.up;
            var feet = Feet;
            for (var i = 0; i < count; i++)
            {
                var spread = Quaternion.Euler(0f, 0f, Random.Range(-60f, 60f)) * back;
                var drift = (Vector2)spread * Random.Range(0.4f, 1.1f) * strength + Vector2.up * Random.Range(0.1f, 0.35f);
                system.Emit(new ParticleSystem.EmitParams
                {
                    position = feet + Random.insideUnitCircle * 0.08f,
                    velocity = drift,
                    startLifetime = Random.Range(0.28f, 0.45f),
                    startSize = Mathf.Round(Random.Range(2f, 3.99f)) / PixelsPerUnit,
                    startColor = DustColor,
                }, 1);
            }
        }

        private void EnsureSystem()
        {
            if (system != null)
                return;
            var go = new GameObject("FootDust");
            go.transform.SetParent(transform, false);
            system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;

            // Yere sürtünür gibi yavaşlar.
            var limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0f;
            limit.dampen = 0.1f;

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            // Işıkla aydınlansın (karanlık köşede parlamasın); yoksa ışıksız.
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader != null)
                renderer.sharedMaterial = new Material(shader);
            if (sprite != null)
            {
                renderer.sortingLayerID = sprite.sortingLayerID;
                renderer.sortingOrder = sprite.sortingOrder - 1;
            }
        }

        private void OnDestroy()
        {
            if (system != null)
            {
                var renderer = system.GetComponent<ParticleSystemRenderer>();
                if (renderer != null && renderer.sharedMaterial != null)
                    Destroy(renderer.sharedMaterial);
            }
        }
    }
}
