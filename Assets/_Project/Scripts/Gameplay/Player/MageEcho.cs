using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Yankı (büyücünün sınıf özelliği; savaşçının Gerilim'inin karşılığı). Türetme (iki element birleşince) ve tepkime
    /// (izli düşmanda) Yankı doldurur; aynı tek elementi tekrar tekrar atmak doldurmaz. Her ışınlanma çıkış noktasında
    /// FaintSeconds'lık soluk bir Yankı bırakır (yalnızca görsel). Bar doluyken ışınlanınca Yankı hayalete döner:
    /// GhostSeconds boyunca büyücünün attığı her büyüyü kendi yerinden tekrar atar (MageCasting); bar boşalır.
    /// Hayalet sürerken Yankı dolmaz. HUD'da can küresinin yanındaki hilallerde görünür (PlayerHud).
    /// </summary>
    public class MageEcho : MonoBehaviour
    {
        public const float Max = 100f;
        public const float PerCombine = 15f;
        public const float PerReaction = 20f;
        public const float FaintSeconds = 1f;
        public const float GhostSeconds = 3f;

        private float current;
        private PlayerDodge dodge;
        private SpriteRenderer body;
        private readonly List<Ghost> ghosts = new List<Ghost>();

        /// <summary>Saat (testler elle verebilir).</summary>
        public static Func<float> Clock = () => Time.time;

        public float Current => current;
        public float Fraction => current / Max;
        public bool IsFull => current >= Max;

        /// <summary>Şu an büyü tekrarlayan hayaletlerin yerleri.</summary>
        public IEnumerable<Vector2> ActiveGhosts
        {
            get
            {
                var now = Clock();
                foreach (var ghost in ghosts)
                    if (ghost.Casts && now < ghost.Until)
                        yield return ghost.Position;
            }
        }

        public bool HasGhost
        {
            get
            {
                foreach (var _ in ActiveGhosts)
                    return true;
                return false;
            }
        }

        /// <summary>Yankı değişti (HUD).</summary>
        public event Action Changed;

        /// <summary>Hayalet doğdu (yer).</summary>
        public event Action<Vector2> GhostSpawned;

        private class Ghost
        {
            public Vector2 Position;
            public float Until;
            public bool Casts;
            public SpriteRenderer Renderer;
        }

        /// <summary>Yankı ekler (hayalet sürerken eklenmez).</summary>
        public void Add(float amount)
        {
            if (amount <= 0f || HasGhost || !enabled)
                return;
            var before = current;
            current = Mathf.Min(Max, current + amount);
            if (!Mathf.Approximately(before, current))
                Changed?.Invoke();
        }

        /// <summary>Işınlanma çıkışı: bar doluysa hayalet (büyü tekrarlar, bar boşalır), değilse soluk Yankı.</summary>
        public void LeaveEcho(Vector2 position)
        {
            var casts = IsFull;
            if (casts)
            {
                current = 0f;
                Changed?.Invoke();
                SfxPlayer.Play(SfxId.ArcaneEcho, position);
                GhostSpawned?.Invoke(position);
            }
            ghosts.Add(new Ghost
            {
                Position = position,
                Until = Clock() + (casts ? GhostSeconds : FaintSeconds),
                Casts = casts,
                Renderer = Application.isPlaying ? CreateImage(position, casts) : null,
            });
        }

        private void OnEnable()
        {
            if (dodge == null)
                dodge = GetComponent<PlayerDodge>();
            if (dodge != null)
                dodge.Blinked += OnBlinked;
        }

        private void OnDisable()
        {
            if (dodge != null)
                dodge.Blinked -= OnBlinked;
            foreach (var ghost in ghosts)
                if (ghost.Renderer != null)
                    Destroy(ghost.Renderer.gameObject);
            ghosts.Clear();
        }

        private void OnBlinked(Vector2 from, Vector2 to) => LeaveEcho(from);

        private void Update()
        {
            var now = Clock();
            for (var i = ghosts.Count - 1; i >= 0; i--)
            {
                var ghost = ghosts[i];
                var left = ghost.Until - now;
                if (ghost.Renderer != null)
                {
                    var total = ghost.Casts ? GhostSeconds : FaintSeconds;
                    var fade = Mathf.Clamp01(left / Mathf.Min(0.4f, total));
                    var c = ghost.Casts ? new Color(0.6f, 0.75f, 1f) : new Color(0.7f, 0.6f, 1f);
                    c.a = (ghost.Casts ? 0.55f + 0.15f * Mathf.Sin(now * 8f) : 0.3f) * fade;
                    ghost.Renderer.color = c;
                }
                if (left > 0f)
                    continue;
                if (ghost.Renderer != null)
                    Destroy(ghost.Renderer.gameObject);
                ghosts.RemoveAt(i);
            }
        }

        /// <summary>Hayaletin görseli: büyücünün o anki karesinin soluk, mavimsi kopyası.</summary>
        private SpriteRenderer CreateImage(Vector2 position, bool casts)
        {
            if (body == null)
                body = GetComponentInChildren<SpriteRenderer>();
            var go = new GameObject(casts ? "EchoGhost" : "EchoFaint");
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            if (body != null)
            {
                renderer.sprite = body.sprite;
                renderer.flipX = body.flipX;
                renderer.sortingLayerID = body.sortingLayerID;
                renderer.sortingOrder = body.sortingOrder - 1;
                go.transform.localScale = body.transform.lossyScale;
                go.transform.position = (Vector3)position + (body.transform.position - transform.position);
            }
            return renderer;
        }
    }
}
