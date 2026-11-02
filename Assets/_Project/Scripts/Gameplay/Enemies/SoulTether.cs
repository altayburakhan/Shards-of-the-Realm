using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Oyuncuyu boss'a bağlayan ruh zinciri: süresi boyunca oyuncu boss'tan length'ten uzağa gidemez. Zincir gerilince
    /// oyuncu geri çekilir ve yankDamage hasar alır (yarım saniyede en fazla bir kez). Süre bitince ya da boss ölünce kopar.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class SoulTether : MonoBehaviour
    {
        public const float YankCooldown = 0.5f;
        /// <summary>Zincir bu kadar fazla gerilirse (birim) çekilme hasar verir.</summary>
        public const float YankSlack = 0.05f;

        private Transform anchor;
        private float length;
        private int yankDamage;
        private float lastYankAt = -10f;
        private Rigidbody2D body;
        private Health health;
        private LineRenderer line;
        private GameObject lineHolder;
        private KnightVfx vfx;
        private readonly System.Collections.Generic.List<SpriteRenderer> links = new System.Collections.Generic.List<SpriteRenderer>();

        public float Remaining { get; private set; }
        public bool IsActive => Remaining > 0f && anchor != null;
        public float Length => length;

        public static SoulTether Bind(GameObject target, Transform anchor, float length, float seconds, int yankDamage,
            KnightVfx vfx = null)
        {
            if (!target.TryGetComponent(out SoulTether tether))
                tether = target.AddComponent<SoulTether>();
            tether.anchor = anchor;
            tether.length = Mathf.Max(0.5f, length);
            tether.Remaining = Mathf.Max(tether.Remaining, seconds);
            tether.yankDamage = yankDamage;
            tether.body = target.GetComponent<Rigidbody2D>();
            tether.health = target.GetComponent<Health>();
            tether.vfx = vfx;
            if (tether.lineHolder == null)
            {
                tether.lineHolder = new GameObject("SoulTetherLine");
                // PixelLab zinciri varsa halkalar dizilir, yoksa düz mor çizgi.
                if (vfx == null || vfx.chainLink == null)
                    tether.line = CreateLine(tether.lineHolder);
            }
            tether.lineHolder.SetActive(true);
            return tether;
        }

        public static LineRenderer CreateLine(GameObject go)
        {
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.startWidth = 0.08f;
            line.endWidth = 0.08f;
            line.textureMode = LineTextureMode.Tile;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader != null)
                line.sharedMaterial = new Material(shader);
            line.startColor = SoulChain.ChainColor;
            line.endColor = SoulChain.ChainColor;
            line.sortingOrder = 6;
            return line;
        }

        public static void Draw(LineRenderer line, Vector3 from, Vector3 to)
        {
            if (line == null)
                return;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
        }

        /// <summary>Oyuncunun izin verilen yeri: zincir boyundan uzaksa boyun ucuna çekilir.</summary>
        public static Vector2 Clamp(Vector2 position, Vector2 anchorPosition, float maxLength)
        {
            var offset = position - anchorPosition;
            return offset.magnitude <= maxLength ? position : anchorPosition + offset.normalized * maxLength;
        }

        /// <summary>Bir fizik adımı: süre azalır, zincir gerildiyse oyuncu çekilir (FixedUpdate'ten; testlerde elle).</summary>
        public void Step(float deltaTime)
        {
            if (!IsActive || (health != null && health.IsDead) ||
                (anchor.TryGetComponent(out Health anchorHealth) && anchorHealth.IsDead))
            {
                Release();
                return;
            }
            Remaining -= deltaTime;
            var position = body != null ? body.position : (Vector2)transform.position;
            var anchorPosition = (Vector2)anchor.position;
            var clamped = Clamp(position, anchorPosition, length);
            if (clamped != position)
            {
                if (body != null)
                {
                    body.position = clamped;
                    // Dışarı doğru hız kalmasın.
                    var outward = (clamped - anchorPosition).normalized;
                    var velocity = body.linearVelocity;
                    var away = Vector2.Dot(velocity, outward);
                    if (away > 0f)
                        body.linearVelocity = velocity - outward * away;
                }
                else
                    transform.position = clamped;
                if ((position - clamped).magnitude > YankSlack && Time.time - lastYankAt >= YankCooldown && health != null &&
                    yankDamage > 0)
                {
                    lastYankAt = Time.time;
                    health.TakeDamageOverTime(yankDamage, anchor.gameObject);
                }
            }
            if (vfx != null && vfx.chainLink != null)
                KnightVfx.LayChain(vfx.chainLink, vfx.material, lineHolder.transform, links, anchorPosition, clamped,
                    KnightVfx.SortingOrder);
            else
                Draw(line, anchorPosition, clamped);
            if (Remaining <= 0f)
                Release();
        }

        private void Release()
        {
            Remaining = 0f;
            if (lineHolder != null)
                lineHolder.SetActive(false);
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        private void OnDestroy()
        {
            if (lineHolder == null)
                return;
            if (Application.isPlaying)
                Destroy(lineHolder);
            else
                DestroyImmediate(lineHolder);
        }
    }
}
