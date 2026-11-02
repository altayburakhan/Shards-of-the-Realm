using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Ruh Zinciri (Lanetli Şövalye): boss'tan oyuncuya doğru düz giden zincir ucu. Oyuncuya değerse oyuncu
    /// SoulTether ile boss'a bağlanır; menzili bitince ya da sahibi ölünce kaybolur. Duvarlardan geçer (ruh). Kaçılabilir.
    /// </summary>
    public class SoulChain : MonoBehaviour
    {
        public static readonly Color ChainColor = new Color(0.7f, 0.35f, 1f, 0.85f);
        public const float HitRadius = 0.45f;

        private Transform owner;
        private Vector2 direction;
        private float speed;
        private float range;
        private float travelled;
        private float tetherLength;
        private float tetherSeconds;
        private int yankDamage;
        private LineRenderer line;
        private KnightVfx vfx;
        private readonly System.Collections.Generic.List<SpriteRenderer> links = new System.Collections.Generic.List<SpriteRenderer>();
        private Transform linkHolder;

        public SoulTether Caught { get; private set; }

        public static SoulChain Launch(Transform owner, Vector2 direction, float speed, float range, float tetherLength,
            float tetherSeconds, int yankDamage, KnightVfx vfx = null)
        {
            var go = new GameObject("SoulChain");
            go.transform.position = owner.position;
            var chain = go.AddComponent<SoulChain>();
            chain.owner = owner;
            chain.direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.down;
            chain.speed = Mathf.Max(0.1f, speed);
            chain.range = Mathf.Max(0.5f, range);
            chain.tetherLength = tetherLength;
            chain.tetherSeconds = tetherSeconds;
            chain.yankDamage = yankDamage;
            chain.vfx = vfx;
            if (vfx != null && vfx.chainLink != null)
            {
                // PixelLab zinciri: halkalar sahibinden uca dizilir; ucunda ruh küresi.
                chain.linkHolder = new GameObject("ChainLinks").transform;
                chain.linkHolder.SetParent(go.transform, false);
                var head = vfx.Loop(vfx.chainHead, go.transform, Vector2.zero, KnightVfx.ChainHeadFps, 60f, KnightVfx.SortingOrder + 1);
                if (head != null)
                    head.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(chain.direction.y, chain.direction.x) * Mathf.Rad2Deg);
            }
            else
                chain.line = SoulTether.CreateLine(go);
            return chain;
        }

        /// <summary>Zamanı ilerletir (Update'ten; testlerde elle).</summary>
        public void Tick(float deltaTime)
        {
            if (owner == null)
            {
                Remove();
                return;
            }
            var step = Mathf.Min(speed * deltaTime, range - travelled);
            travelled += step;
            transform.position = (Vector2)transform.position + direction * step;
            if (linkHolder != null)
                KnightVfx.LayChain(vfx.chainLink, vfx.material, linkHolder, links, owner.position, transform.position,
                    KnightVfx.SortingOrder);
            else
                SoulTether.Draw(line, owner.position, transform.position);
            foreach (var collider in Physics2D.OverlapCircleAll(transform.position, HitRadius))
            {
                var target = collider.GetComponentInParent<Health>();
                if (target == null || target.Faction != Faction.Player || target.IsDead)
                    continue;
                Caught = SoulTether.Bind(target.gameObject, owner, tetherLength, tetherSeconds, yankDamage, vfx);
                SfxPlayer.Play(SfxId.KnightChain, target.transform.position);
                Remove();
                return;
            }
            if (travelled >= range - 0.001f)
                Remove();
        }

        private void Remove()
        {
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }

        private void Update() => Tick(Time.deltaTime);
    }
}
