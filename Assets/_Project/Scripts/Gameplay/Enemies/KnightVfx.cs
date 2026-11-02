using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Lanetli Şövalye'nin PixelLab efektleri (vfx_workbench; Art/Characters/Enemies/CursedKnight/Effects). Kare dizileri
    /// çapaları ortada olacak şekilde kesilmiştir (Tools/enemy_art/import_vfx_clip.py). Boşsa yerine düz şekiller çizilir
    /// (testler, eski prefab'lar). Malzeme ışıktan etkilenmez: karanlık zindanda da parlar.
    /// </summary>
    [Serializable]
    public class KnightVfx
    {
        public const float EchoFps = 16f;
        public const float DashFps = 16f;
        public const float PoofFps = 12f;
        public const float SigilFps = 10f;
        public const float ImpactFps = 12f;
        public const float ChainHeadFps = 12f;
        public const float SkullFps = 10f;
        /// <summary>Kılıç yankısı karesinde hilalin çapadan uzaklığı (px): menzile ölçeklenir.</summary>
        public const float EchoReachPixels = 92f;
        /// <summary>Hayalet izinin boyu (px) ve çizildiği eğim (derece; çizgi hafif yukarı bakar).</summary>
        public const float DashLengthPixels = 170f;
        public const float DashTiltDegrees = 5.5f;
        /// <summary>Mührün çapı (px): kılıcın vurduğu daireye ölçeklenir.</summary>
        public const float SigilDiameterPixels = 74f;
        public const int SortingOrder = 6;
        public static readonly Color ChainTint = new Color(0.85f, 0.7f, 1f, 1f);

        public Sprite[] echoSlash = new Sprite[0];
        public Sprite[] phantomDash = new Sprite[0];
        public Sprite[] phantomPoof = new Sprite[0];
        public Sprite[] bladeSigil = new Sprite[0];
        public Sprite[] bladeImpact = new Sprite[0];
        public Sprite[] chainHead = new Sprite[0];
        public Sprite[] hexSkulls = new Sprite[0];
        [Tooltip("Düşen hayalet kılıç (ucu aşağıda).")]
        public Sprite ghostBlade;
        [Tooltip("Zincirin bir parçası (yatay); zincir boyunca art arda dizilir.")]
        public Sprite chainLink;
        [Tooltip("Işıktan etkilenmeyen sprite malzemesi.")]
        public Material material;
        [Tooltip("Siluet malzemesi (hayalet şövalyenin parlak mor gövdesi).")]
        public Material silhouette;

        public static bool Has(Sprite[] frames) => frames != null && frames.Length > 0;

        /// <summary>Kareler varsa bir kez oynatır (angle derece, 0 = sağ; scale: boy çarpanı).</summary>
        public EffectFlipbook Play(Sprite[] frames, Vector2 position, float angle, float fps, Vector2 scale)
        {
            if (!Has(frames))
                return null;
            var flipbook = EffectFlipbook.Play(frames, position, angle, fps, material, SortingOrder);
            if (flipbook != null)
                flipbook.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            return flipbook;
        }

        /// <summary>Kareler varsa parent'ın üstünde seconds boyunca döngüyle oynatır.</summary>
        public EffectFlipbook Loop(Sprite[] frames, Transform parent, Vector2 offset, float fps, float seconds, int sortingOrder,
            float scale = 1f)
        {
            if (!Has(frames) || parent == null)
                return null;
            var flipbook = EffectFlipbook.PlayLoop(frames, parent, fps, seconds, material, sortingOrder);
            if (flipbook != null)
            {
                flipbook.transform.localPosition = offset;
                flipbook.transform.localScale = Vector3.one * scale;
            }
            return flipbook;
        }

        /// <summary>
        /// Zinciri from'dan to'ya chainLink parçalarıyla döşer (eksik parçaları ekler, fazlasını gizler). links: holder'ın
        /// altındaki parçalar.
        /// </summary>
        public static void LayChain(Sprite link, Material material, Transform holder, List<SpriteRenderer> links,
            Vector2 from, Vector2 to, int sortingOrder)
        {
            if (link == null || holder == null)
                return;
            var path = to - from;
            var length = path.magnitude;
            var step = Mathf.Max(0.05f, link.bounds.size.x * 0.85f);
            var count = Mathf.CeilToInt(length / step);
            var angle = Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg;
            while (links.Count < count)
            {
                var go = new GameObject("ChainLink");
                go.transform.SetParent(holder, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = link;
                if (material != null)
                    renderer.sharedMaterial = material;
                renderer.sortingOrder = sortingOrder;
                // Demir zincire lanetin mor tonu.
                renderer.color = ChainTint;
                links.Add(renderer);
            }
            var direction = length > 0f ? path / length : Vector2.right;
            for (var i = 0; i < links.Count; i++)
            {
                var visible = i < count;
                links[i].enabled = visible;
                if (!visible)
                    continue;
                links[i].transform.SetPositionAndRotation(from + direction * (step * (i + 0.5f)), Quaternion.Euler(0f, 0f, angle));
            }
        }
    }
}
