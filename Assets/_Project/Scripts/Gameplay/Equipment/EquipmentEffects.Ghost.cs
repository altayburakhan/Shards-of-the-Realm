using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Hayalet takımı: Hayalet Kılıcı'yla oyuncu düşmanların içinden geçer; mordan itibaren Z ile birkaç sn duvarların içinden
    /// de geçer (süre bitince duvarın içindeyse en yakın boş zemine çıkar), turuncuda bu sırada içinden geçtiği düşmanlara
    /// vurur. Hayalet Kalkanı'nın R'si oyuncuyu ileri atar ve geride hayaletini bırakır; birkaç sn sonra (mordan itibaren R'ye
    /// yeniden basınca da) hayaletin yerine döner. Takımda Z süresince hareket hızı artar.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Hayalet geçişi (Z): bekleme (sn), oyuncunun saydamlığı, vuruş yarıçapı (birim).</summary>
        public const float GhostPhaseCooldown = 10f;
        public const float GhostPhaseAlpha = 0.5f;
        public const float GhostPhaseHitRadius = 0.45f;
        /// <summary>Hayalet atılması (R): hız (birim/sn), bekleme (sn), geride kalan hayaletin rengi.</summary>
        public const float GhostDashSpeed = 16f;
        public const float GhostDashCooldown = 8f;
        public static readonly Color GhostTint = new Color(0.6f, 0.85f, 1f, 0.45f);
        public const float GhostPuffFps = 12f;
        public const string GhostPhaseSpeedKey = "ghost-phase";
        /// <summary>İçinden geçilen düşmanları/duvarları tarama yarıçapı (birim) ve sıklığı (sn).</summary>
        private const float GhostScanRadius = 8f;
        private const float GhostScanEvery = 0.2f;
        private const float GhostFreeSearchRadius = 8f;

        [Tooltip("Hayalet dumanı (Z başlarken/biterken, R atılırken/dönerken; çapa ortada).")]
        [SerializeField] private Sprite[] ghostPuffFrames = new Sprite[0];

        private static readonly Collider2D[] GhostScan = new Collider2D[64];
        private readonly HashSet<Collider2D> ghostIgnoredBodies = new HashSet<Collider2D>();
        private readonly HashSet<Collider2D> ghostIgnoredWalls = new HashSet<Collider2D>();
        private readonly HashSet<Health> ghostPhaseHits = new HashSet<Health>();
        private float ghostPhaseUntil = float.NegativeInfinity;
        private bool ghostPhasing;
        private float ghostNextScan;
        private GameObject ghostImage;
        private float ghostReturnAt;

        public Sprite[] GhostPuffFrames => ghostPuffFrames;

        public void SetGhostFrames(Sprite[] puff) => ghostPuffFrames = puff ?? new Sprite[0];

        /// <summary>Z'nin duvar geçişi sürüyor mu?</summary>
        public bool IsGhostPhasing => ghostPhasing;

        /// <summary>R'nin bıraktığı hayalet duruyor mu (süre bitince ya da R'yle oraya dönülür)?</summary>
        public bool HasGhostImage => ghostImage != null;

        public Vector2 GhostImagePosition => ghostImage != null ? (Vector2)ghostImage.transform.position : (Vector2)transform.position;

        private bool PassesEnemies => Equipment.Effect(EquipmentEffect.GhostPassEnemies) > 0f;

        /// <summary>Hayalet geçişi (Z): GhostPhaseSeconds boyunca duvarların içinden geçilir; takımda hızlanılır.</summary>
        /// <summary>Telefonda hayalet atılmasının yerine geçen hayalet halinin süresi (sn; SHA-229).</summary>
        public const float MobileGhostSeconds = 1.5f;

        public void StartGhostPhase() => StartGhostPhase(Equipment.Effect(EquipmentEffect.GhostPhaseSeconds));

        /// <summary>Hayalet hali seconds sn (Z ya da telefonda hayalet atılması).</summary>
        public void StartGhostPhase(float seconds)
        {
            if (seconds <= 0f)
                return;
            ghostPhaseUntil = Time.time + seconds;
            ghostPhasing = true;
            ghostPhaseHits.Clear();
            ghostNextScan = float.NegativeInfinity;
            var speed = Equipment.SetEffect(EquipmentEffect.SetGhostPhaseSpeed);
            if (speed > 0f)
                TemporaryStat(GhostPhaseSpeedKey, StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed), seconds);
            SetGhostAlpha(GhostPhaseAlpha);
            GhostPuff(transform.position);
            RefreshGhostCollisions();
        }

        /// <summary>Her kare: içinden geçilen gövdeleri tazeler, turuncuda içinden geçilen düşmana vurur, süresi biten Z'yi bitirir.</summary>
        private void UpdateGhost()
        {
            if (ghostPhasing && Time.time >= ghostPhaseUntil)
                EndGhostPhase();
            if (ghostImage != null && Time.time >= ghostReturnAt)
                ReturnToGhost();
            if (Time.time >= ghostNextScan)
            {
                ghostNextScan = Time.time + GhostScanEvery;
                RefreshGhostCollisions();
            }
            if (ghostPhasing)
            {
                SetGhostAlpha(GhostPhaseAlpha);
                GhostPhaseStrike();
            }
        }

        /// <summary>Düşman gövdeleriyle (ve Z sürerken duvarlarla) çarpışmayı kapatır; artık gerekmeyenleri geri açar.</summary>
        public void RefreshGhostCollisions()
        {
            var own = OwnBodyColliders();
            if (!PassesEnemies && !ghostPhasing && ghostIgnoredBodies.Count == 0 && ghostIgnoredWalls.Count == 0)
                return;
            if (!PassesEnemies)
                RestoreGhostCollisions(ghostIgnoredBodies, own);
            if (!ghostPhasing)
                RestoreGhostCollisions(ghostIgnoredWalls, own);
            if (!PassesEnemies && !ghostPhasing)
                return;
            var count = Physics2D.OverlapCircleNonAlloc(transform.position, GhostScanRadius, GhostScan);
            for (var i = 0; i < count; i++)
            {
                var other = GhostScan[i];
                if (other == null || other.isTrigger || other.transform.IsChildOf(transform))
                    continue;
                HashSet<Collider2D> set = null;
                var health = other.GetComponentInParent<Health>();
                if (health != null)
                {
                    if (PassesEnemies && health.Faction == Faction.Enemy)
                        set = ghostIgnoredBodies;
                }
                else if (ghostPhasing && LineOfSight.Blocks(other))
                    set = ghostIgnoredWalls;
                if (set == null || !set.Add(other))
                    continue;
                foreach (var mine in own)
                    Physics2D.IgnoreCollision(mine, other, true);
            }
        }

        private void RestoreGhostCollisions(HashSet<Collider2D> set, List<Collider2D> own)
        {
            foreach (var other in set)
            {
                if (other == null)
                    continue;
                foreach (var mine in own)
                    Physics2D.IgnoreCollision(mine, other, false);
            }
            set.Clear();
        }

        private List<Collider2D> OwnBodyColliders()
        {
            var own = new List<Collider2D>();
            foreach (var collider in GetComponentsInChildren<Collider2D>())
                if (!collider.isTrigger)
                    own.Add(collider);
            return own;
        }

        /// <summary>Z biter: duvarlarla çarpışma geri gelir; duvarın içindeyse en yakın boş zemine çıkılır.</summary>
        public void EndGhostPhase()
        {
            if (!ghostPhasing)
                return;
            ghostPhasing = false;
            SetGhostAlpha(1f);
            var walls = new List<Collider2D>(ghostIgnoredWalls);
            RestoreGhostCollisions(ghostIgnoredWalls, OwnBodyColliders());
            var here = (Vector2)transform.position;
            if (IsGhostBlocked(here, walls))
                MoveTo(NearestFreeSpot(here, walls));
            GhostPuff(transform.position);
        }

        /// <summary>Turuncu: Z sürerken içinden geçilen her düşmana (Z başına bir kez) hasar. Vurulan sayısını döner.</summary>
        public int GhostPhaseStrike()
        {
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.GhostPhaseDamage));
            if (!ghostPhasing || damage <= 0)
                return 0;
            MeleeHitScanner.FindTargets(transform.position, Vector2.right, GhostPhaseHitRadius, 360f, Faction.Enemy, targets);
            var hits = 0;
            foreach (var target in targets.ToArray())
            {
                if (!ghostPhaseHits.Add(target))
                    continue;
                target.TakeDamage(new DamageInfo(damage, Vector2.zero, 0f, gameObject));
                hits++;
            }
            return hits;
        }

        /// <summary>Oyuncu bu noktada duramaz mı (katı bir engelin ya da duvar karosunun içinde, ya da zeminin dışında)?</summary>
        public bool IsGhostBlocked(Vector2 point, List<Collider2D> walls)
        {
            var radius = VoidStepRadius;
            var count = Physics2D.OverlapCircleNonAlloc(point, radius, GhostScan);
            for (var i = 0; i < count; i++)
            {
                var other = GhostScan[i];
                if (other != null && !other.transform.IsChildOf(transform) && other.GetComponentInParent<Health>() == null &&
                    LineOfSight.Blocks(other))
                    return true;
            }
            // Birleştirilmiş duvar çarpıştırıcısı yalnız kenarlarını bildirir: duvarın içini karolardan anla.
            foreach (var wall in walls)
            {
                if (wall == null || !wall.TryGetComponent(out Tilemap tiles))
                    continue;
                if (HasTileAround(tiles, point, radius))
                    return true;
                var floor = tiles.transform.parent != null ? tiles.transform.parent.Find("Floor") : null;
                if (floor != null && floor.TryGetComponent(out Tilemap floorTiles) &&
                    !floorTiles.HasTile(floorTiles.WorldToCell(point)))
                    return true;
            }
            return false;
        }

        private static bool HasTileAround(Tilemap tiles, Vector2 point, float radius)
        {
            for (var x = -1; x <= 1; x += 2)
            for (var y = -1; y <= 1; y += 2)
                if (tiles.HasTile(tiles.WorldToCell(point + new Vector2(x, y) * radius)))
                    return true;
            return false;
        }

        /// <summary>from'a en yakın, oyuncunun durabileceği nokta (halkalar halinde aranır; bulunamazsa from).</summary>
        public Vector2 NearestFreeSpot(Vector2 from, List<Collider2D> walls)
        {
            for (var r = 0.25f; r <= GhostFreeSearchRadius; r += 0.25f)
            {
                var steps = Mathf.Max(8, Mathf.CeilToInt(2f * Mathf.PI * r / 0.25f));
                var bestFound = false;
                var best = from;
                var bestDistance = float.MaxValue;
                for (var s = 0; s < steps; s++)
                {
                    var angle = s * Mathf.PI * 2f / steps;
                    var point = from + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
                    if (IsGhostBlocked(point, walls))
                        continue;
                    var distance = (point - from).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestFound = true;
                        best = point;
                        bestDistance = distance;
                    }
                }
                if (bestFound)
                    return best;
            }
            return from;
        }

        private void MoveTo(Vector2 point)
        {
            if (TryGetComponent(out Rigidbody2D body))
                body.position = point;
            transform.position = new Vector3(point.x, point.y, transform.position.z);
        }

        private void SetGhostAlpha(float alpha)
        {
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>())
            {
                var color = renderer.color;
                if (!Mathf.Approximately(color.a, alpha))
                    renderer.color = new Color(color.r, color.g, color.b, alpha);
            }
        }

        private void GhostPuff(Vector2 at)
        {
            SfxPlayer.Play(SfxId.Ghost, at);
            if (ghostPuffFrames.Length > 0)
                EffectFlipbook.Play(ghostPuffFrames, at, 0f, GhostPuffFps, EffectMaterial, EquipmentVfx.SortingOrder);
        }

        /// <summary>
        /// Hayalet atılması (R): geride oyuncunun saydam bir kopyası (hayalet) kalır, oyuncu nişan yönünde GhostDashDistance
        /// atılır (duvarın önünde durur; Z sürerken durmaz). GhostReturnSeconds sonra hayaletin yerine dönülür.
        /// </summary>
        public void GhostDash(Vector2 aim)
        {
            var distance = Equipment.Effect(EquipmentEffect.GhostDashDistance);
            if (distance <= 0f)
                return;
            // Telefonda (SHA-229) atılma ve geri dönüş yok: yerinde kısa hayalet hali (düşmanların içinden geçer, hasar almaz).
            if (Core.MobileTuning.Active)
            {
                StartGhostPhase(MobileGhostSeconds);
                if (TryGetComponent(out Health ownHealth))
                    ownHealth.GrantInvulnerability(MobileGhostSeconds);
                return;
            }
            if (ghostImage != null)
                DestroyImmediateOrLater(ghostImage);
            var origin = (Vector2)transform.position;
            ghostImage = CreateGhostImage();
            ghostReturnAt = Time.time + Equipment.Effect(EquipmentEffect.GhostReturnSeconds);
            var direction = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
            var reach = ghostPhasing ? distance : ClearDistance(origin, direction, distance);
            if (reach > 0f)
            {
                if (TryGetComponent(out PlayerMovement movement) && Application.isPlaying)
                    movement.Dash(direction * GhostDashSpeed, reach / GhostDashSpeed);
                else
                    MoveTo(origin + direction * reach);
            }
            GhostPuff(origin);
        }

        /// <summary>Hayaletin yerine döner (süre bitince ya da mordan itibaren R'yle).</summary>
        public void ReturnToGhost()
        {
            if (ghostImage == null)
                return;
            var at = (Vector2)ghostImage.transform.position;
            DestroyImmediateOrLater(ghostImage);
            ghostImage = null;
            if (TryGetComponent(out PlayerMovement movement))
                movement.Dash(Vector2.zero, 0f);
            GhostPuff(transform.position);
            MoveTo(at);
            GhostPuff(at);
        }

        private static void DestroyImmediateOrLater(Object target)
        {
            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }

        /// <summary>Oyuncunun görselinin (bütün katmanlarıyla) o anki saydam, mavimsi kopyası.</summary>
        private GameObject CreateGhostImage()
        {
            var root = new GameObject("PlayerGhost");
            root.transform.position = transform.position;
            foreach (var source in GetComponentsInChildren<SpriteRenderer>())
            {
                if (source.sprite == null || !source.enabled)
                    continue;
                var go = new GameObject(source.name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = source.transform.position;
                go.transform.rotation = source.transform.rotation;
                go.transform.localScale = source.transform.lossyScale;
                var copy = go.AddComponent<SpriteRenderer>();
                copy.sprite = source.sprite;
                copy.flipX = source.flipX;
                copy.flipY = source.flipY;
                copy.sortingLayerID = source.sortingLayerID;
                copy.sortingOrder = source.sortingOrder;
                copy.color = GhostTint;
            }
            return root;
        }

        private void ClearGhost()
        {
            if (ghostPhasing)
                EndGhostPhase();
            if (ghostImage != null)
                DestroyImmediateOrLater(ghostImage);
            ghostImage = null;
            var own = OwnBodyColliders();
            RestoreGhostCollisions(ghostIgnoredBodies, own);
            RestoreGhostCollisions(ghostIgnoredWalls, own);
        }
    }
}
