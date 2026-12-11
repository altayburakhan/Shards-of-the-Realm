using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Yere düşen crafting malzemesi (SHA-99): düşmanın öldüğü yerden yakına savrulur (DropToss), kendi simgesiyle tier
    /// renginde hafif ışıkla süzülür. Oyuncu üstüne gelince ortak envantere girer (MaterialCollector.Grant, ganimet levhası
    /// o zaman çıkar). Bölümden çıkarken ya da zaferde yerde kalanlar CollectAll ile toplanır; ölünce kaybolurlar.
    /// Prefab'sız, kodla kurulur: zindanda da Sandbox'ta da çalışır.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class MaterialPickup : MonoBehaviour
    {
        /// <summary>Simgenin dünyadaki boyu (karo 1 birim).</summary>
        public const float WorldSize = 0.45f;
        public const float PickupRadius = 0.35f;
        public const float TossDistance = 0.6f;
        public const float LightRadius = 0.8f;
        public const float LightIntensity = 0.55f;
        public const int SortingOrder = 2;
        private const float BobHeight = 0.05f;
        private const float BobSpeed = 3f;

        private Transform visual;
        private DropToss toss;
        private float bobOffset;

        public MaterialDrop Drop { get; private set; }
        public bool IsCollected { get; private set; }
        public bool CanCollect => !IsCollected && (toss == null || toss.Landed);

        /// <summary>
        /// origin'den yakına savrulan malzeme yaratır. walkable verilirse iniş yeri yürünebilir hücre olur; index aynı
        /// ölümden düşen malzemeleri ayrı yönlere dağıtır.
        /// </summary>
        public static MaterialPickup Spawn(MaterialDrop drop, Vector3 origin, int index, Func<Vector3, bool> walkable)
        {
            origin.z = 0f;
            var go = new GameObject("MaterialPickup_" + CraftMaterials.Key(drop.Material));
            go.transform.position = origin;
            go.transform.localScale = Vector3.one * Core.MobileTuning.LootScale;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = PickupRadius;
            var pickup = go.AddComponent<MaterialPickup>();
            pickup.Drop = drop;

            var sprite = new GameObject("Sprite");
            sprite.transform.SetParent(go.transform, false);
            var renderer = sprite.AddComponent<SpriteRenderer>();
            renderer.sprite = CraftMaterials.Icon(drop.Material);
            renderer.sortingOrder = SortingOrder;
            if (renderer.sprite != null)
                sprite.transform.localScale = Vector3.one *
                    (WorldSize / Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y));
            pickup.visual = sprite.transform;

            var light = new GameObject("Glow").AddComponent<Light2D>();
            light.transform.SetParent(go.transform, false);
            light.lightType = Light2D.LightType.Point;
            light.color = EquipmentTiers.ColorOf(drop.Tier);
            light.pointLightOuterRadius = LightRadius;
            light.pointLightInnerRadius = LightRadius * 0.25f;
            light.intensity = LightIntensity;

            var seed = (ulong)UnityEngine.Random.Range(0, int.MaxValue) + (ulong)index * 7919UL;
            var target = DropToss.Landing(origin, seed, TossDistance, walkable);
            pickup.toss = go.AddComponent<DropToss>();
            pickup.toss.Begin(origin, target);
            return pickup;
        }

        /// <summary>Yerdeki bütün malzemeleri toplar (bölüm sonu, zafer); tek kayıt yazımı. Toplanan sayısını döner.</summary>
        public static int CollectAll()
        {
            var drops = new List<MaterialDrop>();
            foreach (var pickup in FindObjectsByType<MaterialPickup>(FindObjectsInactive.Exclude))
            {
                if (pickup.IsCollected)
                    continue;
                pickup.IsCollected = true;
                drops.Add(pickup.Drop);
                Destroy(pickup.gameObject);
            }
            MaterialCollector.Grant(drops);
            return drops.Count;
        }

        /// <summary>Oyuncu aldı: envantere yazar, ses çalar, yok olur.</summary>
        public bool Collect()
        {
            if (!CanCollect)
                return false;
            IsCollected = true;
            MaterialCollector.Grant(new[] { Drop });
            SfxPlayer.Play(SfxId.ItemPickup, transform.position);
            Destroy(gameObject);
            return true;
        }

        private void Awake()
        {
            bobOffset = UnityEngine.Random.value * Mathf.PI * 2f;
            if (toss == null)
                toss = GetComponent<DropToss>();
        }

        private void Update()
        {
            if (visual != null && (toss == null || toss.Landed))
                visual.localPosition = new Vector3(0f, Mathf.Sin(Time.time * BobSpeed + bobOffset) * BobHeight, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (ExitPortal.IsPlayer(other))
                Collect();
        }

        private void OnTriggerStay2D(Collider2D other) => OnTriggerEnter2D(other);
    }
}
