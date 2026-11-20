using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Büyücünün efektleri (SHA-34): her biçim ve elementin kendi görseli. Kareler PixelLab'den (MageVfx) ve eşya
    /// efektlerinden (EquipmentEffects: Anka ateş topu, magma püskürtmesi, buz dalgası, yıldırım, kor patlaması, hayalet
    /// dumanı, cüce yer sarsıntısı, kalkan halkası, yıldız patlaması, kök sarmaşığı, boşluk adımı, gizem yankısı). Kare
    /// yoksa (testler) eski kodla çizilen kürecik/çizgi görsellerine düşer.
    /// </summary>
    public partial class MageCasting
    {
        public const float SpraySeconds = 0.3f;
        public const float RingSeconds = 0.4f;
        public const float ImpactSeconds = 0.4f;
        public const float BoltVisualScale = 0.6f;
        public const float FireBoltVisualScale = 0.3f;
        // Kalkan halkasının yarı genişliği ~1 birim, zincir yıldırımının boyu 2 birim (ölçek 1'de).
        private const float BeamArtWidth = 0.3f;

        private EquipmentEffects fx;

        private EquipmentEffects Fx => fx != null ? fx : fx = GetComponent<EquipmentEffects>();

        private Material FxMaterial => glowMaterial != null ? glowMaterial : Fx != null ? Fx.EffectMaterial : null;

        private Sprite[] FxFrames(System.Func<EquipmentEffects, Sprite[]> pick) => Fx != null ? pick(Fx) : null;

        /// <summary>Elementin simgesi (HUD, iz, tepkime); PixelLab simgesi yoksa kodla çizilen küre.</summary>
        public static Sprite ElementIcon(MagicElement element)
        {
            var icon = MageVfx.Icon(element);
            return icon != null ? icon : ElementSprite(element);
        }

        private EffectFlipbook PlayFx(Sprite[] frames, Vector2 at, float angle, float scale, Color tint, float seconds) =>
            MageVfx.Play(frames, at, angle, new Vector2(scale, scale), tint, seconds, FxMaterial);

        /// <summary>Mermiye elementin görselini giydirir (Ateş: dönen ateş topu; diğerleri PixelLab mermisi).</summary>
        private void DressBolt(GameObject bolt, SpriteRenderer renderer, MagicElement element, float seconds)
        {
            if (!Application.isPlaying)
                return;
            if (element == MagicElement.Fire)
            {
                var frames = FxFrames(e => e.PhoenixBoltFrames);
                var flame = MageVfx.Loop(frames, bolt.transform, 16f, seconds + 0.5f, FireBoltVisualScale * bolt.transform.lossyScale.x,
                    Color.white, FxMaterial, sortingOrder);
                if (flame != null)
                {
                    flame.transform.localRotation = Quaternion.identity;
                    renderer.enabled = false;
                }
                return;
            }
            var sprite = MageVfx.Bolt(element);
            if (sprite == null)
                return;
            var visual = new GameObject("Visual");
            visual.transform.SetParent(bolt.transform, false);
            visual.transform.localScale = Vector3.one * BoltVisualScale;
            var image = visual.AddComponent<SpriteRenderer>();
            image.sprite = sprite;
            image.sortingOrder = sortingOrder;
            if (FxMaterial != null)
                image.sharedMaterial = FxMaterial;
            renderer.enabled = false;
        }

        /// <summary>Merminin söndüğü yer: elementin vuruş patlaması.</summary>
        private void ShowImpact(Vector2 point, MagicElement? element, float scale)
        {
            if (!Application.isPlaying)
                return;
            EffectFlipbook played;
            switch (element)
            {
                case null:
                    played = PlayFx(FxFrames(e => e.ArcaneEchoFrames), point, 0f, 0.6f * scale, Color.white, ImpactSeconds);
                    break;
                case MagicElement.Fire:
                    played = PlayFx(FxFrames(e => e.EmberBurstFrames), point, 0f, 0.45f * scale, Color.white, ImpactSeconds);
                    break;
                case MagicElement.Magma:
                    played = PlayFx(MageVfx.Frames(MageVfx.MagmaBurst), point, 0f, 0.9f * scale, Color.white, ImpactSeconds);
                    break;
                case MagicElement.Lightning:
                    played = PlayFx(FxFrames(e => e.SurgeFrames), point, 0f, 0.9f * scale, Color.white, ImpactSeconds);
                    break;
                case MagicElement.Storm:
                    played = PlayFx(MageVfx.Frames(MageVfx.StormHit), point, 0f, 0.9f * scale, Color.white, ImpactSeconds);
                    break;
                case MagicElement.StormCloud:
                    played = PlayFx(MageVfx.Frames(MageVfx.StormCloudStrike), point, 0f, 0.8f * scale, Color.white, ImpactSeconds);
                    break;
                case MagicElement.Obsidian:
                    played = PlayFx(MageVfx.Frames(MageVfx.ObsidianShatter), point, 0f, 0.8f * scale, Color.white, ImpactSeconds);
                    break;
                case MagicElement.Earth:
                    played = PlayFx(FxFrames(e => e.DwarfSlamFrames), point, 0f, 0.6f * scale, Color.white, ImpactSeconds);
                    break;
                case MagicElement.Crystal:
                    played = PlayFx(FxFrames(e => e.StarBurstFrames), point, 0f, 0.6f * scale, ElementColor(MagicElement.Crystal),
                        ImpactSeconds);
                    break;
                default:
                    played = PlayFx(FxFrames(e => e.GhostPuffFrames), point, 0f, 0.6f * scale, ElementColor(element.Value),
                        ImpactSeconds);
                    break;
            }
            if (played == null)
                Spark(point, element.HasValue ? ElementSprite(element.Value) : BoltSprite(), scale);
        }

        /// <summary>Koni püskürtme: Ateş/Magma alev, Su buz dalgası, Gök Gürültüsü ses dalgası, diğerleri boyalı dalga.</summary>
        private bool ShowSpray(Vector2 origin, Vector2 aim, float length, float arc, MagicElement element)
        {
            Sprite[] frames;
            var tint = Color.white;
            switch (element)
            {
                case MagicElement.Fire:
                case MagicElement.Magma:
                    frames = FxFrames(e => e.MagmaSprayFrames);
                    break;
                case MagicElement.Water:
                    frames = FxFrames(e => e.IceWaveFrames);
                    break;
                case MagicElement.Thunder:
                    frames = MageVfx.SoundFrames;
                    tint = ElementColor(element);
                    break;
                case MagicElement.Steam:
                    frames = MageVfx.Frames(MageVfx.SteamSpray);
                    break;
                case MagicElement.Poison:
                    frames = MageVfx.Frames(MageVfx.PoisonSpray);
                    break;
                case MagicElement.RotFlame:
                    frames = MageVfx.Frames(MageVfx.RotFlameSpray);
                    break;
                default:
                    frames = MageVfx.WaveFrames;
                    tint = ElementColor(element);
                    break;
            }
            if (frames == null || frames.Length == 0)
                return false;
            var scale = length / MageVfx.HalfWidth(frames);
            var angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            return MageVfx.Play(frames, origin, angle, new Vector2(scale, scale * Mathf.Clamp(arc / 60f, 0.8f, 1.8f)), tint,
                SpraySeconds, FxMaterial) != null;
        }

        /// <summary>
        /// İki nokta arasında ışın: Fırtına (ve Yıldırım Bulutu) elektrikli su akımı, Prizma gökkuşağı huzmesi; ötekiler
        /// elementin rengine boyanan yıldırım (ışın, zincir).
        /// </summary>
        private void ShowBolt(Vector2 from, Vector2 to, float width, MagicElement element)
        {
            if (!Application.isPlaying)
                return;
            if (ShowBeamArt(from, to, width, element))
                return;
            var frames = FxFrames(e => e.ChainFrames);
            var delta = to - from;
            var tint = element == MagicElement.Lightning ? Color.white : ElementColor(element);
            var played = MageVfx.Play(frames, (from + to) / 2f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg,
                new Vector2(Mathf.Max(0.1f, delta.magnitude / EquipmentEffects.ChainArtLength),
                    Mathf.Clamp(width / BeamArtWidth, 0.8f, 2f)), tint, ImpactSeconds, FxMaterial);
            // Işının çekirdeği: kareler olsa da ince parlak çizgi (okunurluk); yoksa tam genişlik.
            Line(from, to, played != null ? width * 0.4f : width, ElementColor(element));
        }

        /// <summary>Türetilmiş elementin kendi ışını (çapa başlangıçta, sağa uzanır). Gösterildiyse true.</summary>
        private bool ShowBeamArt(Vector2 from, Vector2 to, float width, MagicElement element)
        {
            Sprite[] frames;
            var tint = Color.white;
            switch (element)
            {
                case MagicElement.Storm:
                    frames = MageVfx.Frames(MageVfx.StormBeam);
                    break;
                case MagicElement.StormCloud:
                    frames = MageVfx.Frames(MageVfx.StormBeam);
                    tint = Color.Lerp(Color.white, ElementColor(element), 0.6f);
                    break;
                case MagicElement.Prism:
                    frames = MageVfx.Frames(MageVfx.PrismBeam);
                    break;
                default:
                    return false;
            }
            var delta = to - from;
            if (frames.Length == 0 || delta.sqrMagnitude < 0.0001f)
                return false;
            var scale = delta.magnitude / MageVfx.HalfWidth(frames);
            return MageVfx.Play(frames, from, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg,
                new Vector2(scale, Mathf.Clamp(width / BeamArtWidth, 0.8f, 2f)), tint, ImpactSeconds, FxMaterial) != null;
        }

        /// <summary>Yıldırım Bulutu'nun çarpması: hedefin üstünde kara bulut, inen şimşek (kare yoksa yukarıdan yıldırım).</summary>
        private void ShowCloudStrike(Vector2 at)
        {
            if (!Application.isPlaying)
                return;
            if (PlayFx(MageVfx.Frames(MageVfx.StormCloudStrike), at, 0f, 1f, Color.white, ImpactSeconds) == null)
                ShowBolt(at + Vector2.up * 1.6f, at, 0.12f, MagicElement.Lightning);
        }

        /// <summary>Halka: elementin renginde genişleyen kalkan halkası ve üstüne elementin efekti.</summary>
        private void ShowRing(Vector2 center, float radius, MagicElement element)
        {
            if (!Application.isPlaying)
                return;
            var ring = FxFrames(e => e.ShieldSlamFrames);
            var shown = PlayFx(ring, center, 0f, radius / MageVfx.HalfWidth(ring), ElementColor(element), RingSeconds) != null;
            switch (element)
            {
                case MagicElement.Fire:
                    var aura = FxFrames(e => e.FireAuraBehind);
                    shown |= PlayFx(aura, center, 0f, radius / MageVfx.HalfWidth(aura), Color.white, RingSeconds + 0.1f) != null;
                    break;
                case MagicElement.Magma:
                    var lava = MageVfx.Frames(MageVfx.MagmaBurst);
                    shown |= PlayFx(lava, center, 0f, radius / MageVfx.HalfWidth(lava), Color.white, RingSeconds + 0.1f) != null;
                    break;
                case MagicElement.Storm:
                    var splash = MageVfx.Frames(MageVfx.StormHit);
                    shown |= PlayFx(splash, center, 0f, radius / MageVfx.HalfWidth(splash), Color.white, RingSeconds) != null;
                    break;
                case MagicElement.Obsidian:
                    var glass = MageVfx.Frames(MageVfx.ObsidianShatter);
                    shown |= PlayFx(glass, center, 0f, radius / MageVfx.HalfWidth(glass), Color.white, RingSeconds) != null;
                    break;
                case MagicElement.Earth:
                    shown |= PlayFx(FxFrames(e => e.DwarfSlamFrames), center, 0f, radius * 0.8f, Color.white, RingSeconds) != null;
                    break;
                case MagicElement.Crystal:
                    shown |= PlayFx(FxFrames(e => e.StarBurstFrames), center, 0f, radius * 0.7f, ElementColor(element), RingSeconds) != null;
                    break;
                case MagicElement.Lightning:
                    shown |= PlayFx(FxFrames(e => e.SurgeFrames), center, 0f, radius * 1.2f, Color.white, RingSeconds) != null;
                    break;
                default:
                    var puff = FxFrames(e => e.GhostPuffFrames);
                    for (var i = 0; i < 6; i++)
                    {
                        var dir = (Vector2)(Quaternion.Euler(0f, 0f, i * 60f) * Vector2.right);
                        shown |= PlayFx(puff, center + dir * radius * 0.7f, 0f, 0.5f, ElementColor(element), RingSeconds) != null;
                    }
                    break;
            }
            if (shown)
                return;
            var sprite = ElementSprite(element);
            const int motes = 18;
            for (var i = 0; i < motes; i++)
            {
                var dir = (Vector2)(Quaternion.Euler(0f, 0f, i * 360f / motes) * Vector2.right);
                Mote(center + dir * 0.3f, dir * (radius - 0.3f), sprite, 0.25f, 1f, 1.4f);
            }
        }

        /// <summary>Kalıcı alanın görseli: Buhar bulutu her tıkta duman tüttürür, Magma zemini alev halkasıyla yanar.</summary>
        private void DressZone(MageZone zone, MagicElement element)
        {
            if (zone == null || !Application.isPlaying)
                return;
            if (element == MagicElement.Magma)
            {
                var aura = FxFrames(e => e.FireAuraBehind);
                MageVfx.Loop(aura, zone.transform, 12f, zone.Seconds, zone.Radius / MageVfx.HalfWidth(aura), Color.white,
                    FxMaterial, sortingOrder - 7);
                return;
            }
            zone.SetPuffs(FxFrames(e => e.GhostPuffFrames), 0.6f, ElementColor(element), FxMaterial);
        }

        /// <summary>Tepkimenin patlaması (düşmanın üstünde), üstünde tepkimenin simgesi.</summary>
        private void ShowReaction(Vector2 at, MagicElement reaction)
        {
            if (!Application.isPlaying)
                return;
            switch (reaction)
            {
                case MagicElement.Steam:
                    PlayFx(FxFrames(e => e.GhostPuffFrames), at, 0f, 1.2f, ElementColor(reaction), ImpactSeconds + 0.2f);
                    break;
                case MagicElement.Poison:
                    PlayFx(FxFrames(e => e.RootVineFrames), at, 0f, 1.4f, Color.white, ImpactSeconds + 0.2f);
                    PlayFx(FxFrames(e => e.GhostPuffFrames), at, 0f, 0.9f, ElementColor(reaction), ImpactSeconds);
                    break;
                case MagicElement.Magma:
                    PlayFx(MageVfx.Frames(MageVfx.MagmaBurst), at, 0f, 1.3f, Color.white, ImpactSeconds + 0.1f);
                    break;
                case MagicElement.Storm:
                    PlayFx(MageVfx.Frames(MageVfx.StormHit), at, 0f, 1.3f, Color.white, ImpactSeconds);
                    break;
                case MagicElement.Thunder:
                    var ring = FxFrames(e => e.ShieldSlamFrames);
                    if (PlayFx(ring, at, 0f, ReactionThunderRadius / MageVfx.HalfWidth(ring), ElementColor(reaction),
                            RingSeconds) == null)
                        Burst(at, ReactionThunderRadius, MagicElement.Thunder);
                    break;
                default:
                    PlayFx(FxFrames(e => e.StarBurstFrames), at, 0f, 0.9f, ElementColor(reaction), ImpactSeconds + 0.1f);
                    break;
            }
            Spark(at + Vector2.up * 0.6f, ElementIcon(reaction), 0.9f);
        }

        /// <summary>Işınlanma: kalkışta ve varışta boşluk adımı, arada sönen iz.</summary>
        private void ShowBlink(Vector2 from, Vector2 to)
        {
            var step = FxFrames(e => e.VoidStepFrames);
            var shown = PlayFx(step, from, 0f, 0.8f, Color.white, 0.35f) != null;
            PlayFx(step, to, 0f, 0.8f, Color.white, 0.35f);
            if ((to - from).sqrMagnitude > 0.01f)
                Line(from, to, 0.12f, new Color(0.6f, 0.5f, 1f));
            if (shown)
                return;
            var sprite = BoltSprite();
            for (var i = 0; i < 10; i++)
            {
                var dir = (Vector2)(Quaternion.Euler(0f, 0f, i * 36f) * Vector2.right);
                Mote(from, dir * 0.6f, sprite, 0.25f, 1.2f, 0.4f);
                Mote(to + dir * 0.7f, -dir * 0.6f, sprite, 0.2f, 0.5f, 1.3f);
            }
            Spark(to, sprite, 2f);
        }

        /// <summary>Yankı hayaleti doğdu: hayaletin yerinde gizem yankısı.</summary>
        private void OnGhostSpawned(Vector2 at) =>
            PlayFx(FxFrames(e => e.ArcaneEchoFrames), at, 0f, 1.4f, Color.white, 0.5f);
    }
}
