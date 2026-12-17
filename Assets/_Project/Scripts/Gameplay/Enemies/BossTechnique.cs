using System.Collections;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>Tapınak bosslarının kendi saldırısı (SHA-283).</summary>
    public enum BossTechniqueKind
    {
        /// <summary>Taş Bekçi: gözleri parlar, önündeki geniş koni oyuncuyu izler; kilitlenince taşlaştırır (hasar + sersemletme).</summary>
        PetrifyGaze,
        /// <summary>Yılan Ana: oyuncunun yerine ve çevresine zehir tükürür; düştüğü yerde zehirli gölcük kalır.</summary>
        VenomSpit,
        /// <summary>Kök Kral: yelpaze gibi üç sıra kök yerin altından oyuncuya doğru sürünüp fışkırır.</summary>
        CreepingRoots,
    }

    /// <summary>
    /// Boss'un saldırı düzenine (BossPattern) ek, kendi bekleme süresiyle gelen bölgeye özgü saldırısı (SHA-283).
    /// Boss kovalarken (Chase) sırası gelirse başlar; sürerken BossController hareketi ve düzeni bekletir (Busy).
    /// Öfkede daha güçlüdür (daha çok tükürük, daha çok kök sırası, daha hızlı bakış).
    /// </summary>
    [RequireComponent(typeof(BossController))]
    public class BossTechnique : MonoBehaviour
    {
        private const int TelegraphOrder = 2;
        private static readonly Color StoneColor = new Color(0.85f, 0.95f, 0.7f, 1f);
        private static readonly Color PoisonColor = new Color(0.45f, 1f, 0.3f, 1f);
        private static readonly Color RootColor = new Color(1f, 0.15f, 0.1f, 1f);

        [SerializeField] private BossTechniqueKind kind;
        [SerializeField] private float cooldown = 9f;
        [Tooltip("Zehir gölcüğünün duman kareleri (Yılan Ana).")]
        [SerializeField] private Sprite[] puffFrames = new Sprite[0];
        [SerializeField] private Material effectMaterial;

        private BossController boss;
        private Rigidbody2D body;
        private Coroutine running;
        private float readyAt;
        private readonly List<SpriteRenderer> marks = new List<SpriteRenderer>();
        private readonly List<Health> hits = new List<Health>();

        public BossTechniqueKind Kind => kind;
        public bool Busy => running != null;

        public void Configure(BossTechniqueKind newKind, float seconds, Sprite[] puff, Material material)
        {
            kind = newKind;
            cooldown = seconds;
            puffFrames = puff ?? new Sprite[0];
            effectMaterial = material;
        }

        private void Awake()
        {
            boss = GetComponent<BossController>();
            body = GetComponent<Rigidbody2D>();
        }

        private void OnEnable() => readyAt = Time.time + cooldown * 0.6f;

        private void OnDisable() => Cancel();

        private void OnDestroy()
        {
            foreach (var mark in marks)
                if (mark != null)
                    Destroy(mark.gameObject);
        }

        private bool Enraged => boss.IsEnraged;

        private bool InReach(float distance) => kind switch
        {
            BossTechniqueKind.PetrifyGaze => distance <= 5.5f,
            BossTechniqueKind.VenomSpit => distance >= 1.5f && distance <= 8f,
            _ => distance <= 7f,
        };

        /// <summary>Boss kovalarken her adımda: sırası geldiyse saldırıyı başlatır (true).</summary>
        public bool TryBegin(Transform target, Vector2 toTarget)
        {
            if (Busy || target == null || Time.time < readyAt || !InReach(toTarget.magnitude))
                return false;
            running = StartCoroutine(Run(target));
            return true;
        }

        public void Cancel()
        {
            if (running != null)
                StopCoroutine(running);
            running = null;
            HideMarks();
        }

        private IEnumerator Run(Transform target)
        {
            body.linearVelocity = Vector2.zero;
            switch (kind)
            {
                case BossTechniqueKind.PetrifyGaze:
                    yield return PetrifyGaze(target);
                    break;
                case BossTechniqueKind.VenomSpit:
                    yield return VenomSpit(target);
                    break;
                case BossTechniqueKind.CreepingRoots:
                    yield return CreepingRoots(target);
                    break;
            }
            HideMarks();
            yield return new WaitForSeconds(boss.Tuning.recoverSeconds);
            readyAt = Time.time + cooldown * (Enraged ? 0.75f : 1f);
            running = null;
        }

        // ---- Taş Bekçi: Taşlaştıran Bakış ----

        private IEnumerator PetrifyGaze(Transform target)
        {
            const float reach = 6f;
            var arc = Enraged ? 80f : 65f;
            var track = Enraged ? 0.9f : 1.2f;
            const float lockSeconds = 0.4f;
            var cone = Mark(0);
            cone.sprite = TelegraphShapes.Cone(arc);
            cone.transform.localScale = Vector3.one * reach;
            var aim = Direction(target);
            boss.PlayTechniqueClip(BossAttack.Slam, aim, track + lockSeconds);
            SfxPlayer.Play(SfxId.BossTelegraph, body.position);

            // İzler: koni oyuncuya doğru yavaşça döner.
            var start = Time.time;
            while (Time.time - start < track)
            {
                if (target == null)
                    yield break;
                aim = Vector3.RotateTowards(aim, Direction(target), 100f * Mathf.Deg2Rad * Time.deltaTime, 0f);
                boss.SetAim(aim);
                PlaceCone(cone, aim, Mathf.Lerp(0.1f, 0.35f, (Time.time - start) / track), StoneColor);
                body.linearVelocity = Vector2.zero;
                yield return null;
            }
            // Kilitlendi: koni kırmızılaşır, oyuncunun kaçma fırsatı.
            start = Time.time;
            while (Time.time - start < lockSeconds)
            {
                PlaceCone(cone, aim, Mathf.Lerp(0.35f, 0.6f, (Time.time - start) / lockSeconds), RootColor);
                body.linearVelocity = Vector2.zero;
                yield return null;
            }
            SfxPlayer.Play(SfxId.BossSlam, body.position);
            MeleeHitScanner.FindTargets(body.position, aim, reach, arc, Faction.Player, hits);
            var damage = Mathf.Max(1, Mathf.RoundToInt(boss.SlamDamage * 0.7f));
            foreach (var victim in hits)
            {
                var push = ((Vector2)victim.transform.position - body.position).normalized;
                var blocked = victim.TryGetComponent(out PlayerCombat guard) && guard.Blocks(push);
                victim.TakeDamage(new DamageInfo(damage, push, 4f, gameObject));
                // Taşlaşma: kısa süre kıpırdayamaz (kalkanla karşılayan kurtulur).
                if (!blocked && !victim.IsDead && victim.TryGetComponent(out Stagger stagger))
                    stagger.Apply(push * 2f, victim.KnockbackSeconds, Enraged ? 0.9f : 0.7f);
            }
            if (TryGetComponent(out BossEffects effects))
                effects.Shake(0.3f);
            // Bakışın izi: koni beyazlayıp söner.
            start = Time.time;
            while (Time.time - start < 0.3f)
            {
                PlaceCone(cone, aim, Mathf.Lerp(0.7f, 0f, (Time.time - start) / 0.3f), Color.white);
                yield return null;
            }
        }

        private void PlaceCone(SpriteRenderer cone, Vector2 aim, float alpha, Color color)
        {
            cone.transform.position = body.position;
            cone.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            cone.color = new Color(color.r, color.g, color.b, alpha);
            cone.enabled = true;
        }

        // ---- Yılan Ana: Zehir Tükürüğü ----

        private IEnumerator VenomSpit(Transform target)
        {
            var count = Enraged ? 5 : 3;
            var points = new List<Vector2> { target.position };
            for (var i = 1; i < count; i++)
                points.Add((Vector2)target.position + Random.insideUnitCircle.normalized * Random.Range(1.4f, 2.6f));
            var aim = Direction(target);
            boss.SetAim(aim);
            const float windup = 0.7f;
            boss.PlayTechniqueClip(BossAttack.Slash, aim, windup);
            for (var i = 0; i < points.Count; i++)
            {
                var mark = Mark(i);
                mark.sprite = TelegraphShapes.Circle;
                mark.transform.position = points[i];
                mark.transform.rotation = Quaternion.identity;
                mark.transform.localScale = Vector3.one * SporeCloud.Radius * 2f;
                mark.color = new Color(PoisonColor.r, PoisonColor.g, PoisonColor.b, 0.15f);
                mark.enabled = true;
            }
            SfxPlayer.Play(SfxId.BossTelegraph, body.position, 0.7f);
            yield return Wait(windup);

            // Tükürükler kavisle uçar; indikleri yerde gölcük.
            const float flight = 0.6f;
            var globs = new List<SpriteRenderer>();
            for (var i = 0; i < points.Count; i++)
            {
                var glob = Mark(points.Count + i);
                glob.sprite = TelegraphShapes.Circle;
                glob.transform.localScale = Vector3.one * 0.35f;
                glob.color = new Color(0.55f, 1f, 0.4f, 0.95f);
                glob.sortingOrder = KnightVfx.SortingOrder;
                glob.enabled = true;
                globs.Add(glob);
            }
            SfxPlayer.Play(SfxId.VineLash, body.position);
            var from = body.position;
            var start = Time.time;
            while (Time.time - start < flight)
            {
                var t = (Time.time - start) / flight;
                for (var i = 0; i < globs.Count; i++)
                {
                    var p = Vector2.Lerp(from, points[i], t) + Vector2.up * Mathf.Sin(t * Mathf.PI) * 1.6f;
                    globs[i].transform.position = p;
                    marks[i].color = new Color(PoisonColor.r, PoisonColor.g, PoisonColor.b, Mathf.Lerp(0.15f, 0.5f, t));
                }
                body.linearVelocity = Vector2.zero;
                yield return null;
            }
            HideMarks();
            var tick = Mathf.Max(1, Mathf.RoundToInt(boss.SlashDamage * 0.18f));
            var damage = Mathf.Max(1, Mathf.RoundToInt(boss.SlashDamage * 0.5f));
            foreach (var point in points)
            {
                SporeCloud.Spawn(point, tick, gameObject, puffFrames, effectMaterial);
                MeleeHitScanner.FindTargets(point, Vector2.right, SporeCloud.Radius * 0.8f, 360f, Faction.Player, hits);
                foreach (var victim in hits)
                    victim.TakeDamage(new DamageInfo(damage, ((Vector2)victim.transform.position - point).normalized, 3f, gameObject));
            }
        }

        // ---- Kök Kral: Sürünen Kökler ----

        private IEnumerator CreepingRoots(Transform target)
        {
            const float length = 7.5f;
            const float step = 0.75f;
            const float speed = 7f;
            const float hitRadius = 0.55f;
            var lanes = Enraged ? 5 : 3;
            var spread = Enraged ? 22f : 28f;
            var aim = Direction(target);
            boss.SetAim(aim);
            var directions = new List<Vector2>();
            for (var i = 0; i < lanes; i++)
                directions.Add(Rotate(aim, (i - (lanes - 1) * 0.5f) * spread));
            const float windup = 0.9f;
            boss.PlayTechniqueClip(BossAttack.BladeRain, aim, windup);
            for (var i = 0; i < directions.Count; i++)
            {
                var line = Mark(i);
                line.sprite = TelegraphShapes.Line;
                line.transform.position = body.position;
                line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(directions[i].y, directions[i].x) * Mathf.Rad2Deg);
                line.transform.localScale = new Vector3(length, hitRadius * 2f, 1f);
                line.color = new Color(RootColor.r, RootColor.g, RootColor.b, 0.15f);
                line.enabled = true;
            }
            SfxPlayer.Play(SfxId.BossTelegraph, body.position);
            var start = Time.time;
            while (Time.time - start < windup)
            {
                var alpha = Mathf.Lerp(0.15f, 0.5f, (Time.time - start) / windup);
                for (var i = 0; i < directions.Count; i++)
                    marks[i].color = new Color(RootColor.r, RootColor.g, RootColor.b, alpha);
                body.linearVelocity = Vector2.zero;
                yield return null;
            }
            HideMarks();
            if (TryGetComponent(out BossEffects effects))
                effects.Shake(0.2f);

            // Kökler sıra sıra fışkırır; bir sıra oyuncuya bir kez vurur.
            var origin = body.position;
            var struck = new HashSet<Health>();
            var damage = Mathf.Max(1, Mathf.RoundToInt(boss.SlamDamage * 0.6f));
            var vfx = boss.KnightVfx;
            var row = 0;
            for (var d = step; d <= length; d += step, row++)
            {
                for (var i = 0; i < directions.Count; i++)
                {
                    var point = origin + directions[i] * d;
                    if (!Physics2DOpen(origin, point))
                        continue;
                    vfx?.Play(vfx.bladeImpact, point, 0f, KnightVfx.ImpactFps, Vector2.one * 0.7f);
                    MeleeHitScanner.FindTargets(point, Vector2.right, hitRadius, 360f, Faction.Player, hits);
                    foreach (var victim in hits)
                    {
                        if (!struck.Add(victim))
                            continue;
                        var push = directions[i];
                        victim.TakeDamage(new DamageInfo(damage, push, 6f, gameObject));
                    }
                }
                if (row % 3 == 0)
                    SfxPlayer.Play(SfxId.Root, origin + aim * d, 0.6f);
                yield return Wait(step / speed);
            }
        }

        /// <summary>Kök duvarın içinden geçmez: başlangıçla nokta arasında duvar yoksa true.</summary>
        private static bool Physics2DOpen(Vector2 from, Vector2 to) => LineOfSight.IsClear(from, to);

        // ---- Ortak ----

        private Vector2 Direction(Transform target)
        {
            var v = (Vector2)target.position - body.position;
            return v.sqrMagnitude > 0.0001f ? v.normalized : boss.Aim;
        }

        private IEnumerator Wait(float seconds)
        {
            var start = Time.time;
            while (Time.time - start < seconds)
            {
                body.linearVelocity = Vector2.zero;
                yield return null;
            }
        }

        private SpriteRenderer Mark(int index)
        {
            while (marks.Count <= index)
            {
                var go = new GameObject("BossTechniqueMark");
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = TelegraphOrder;
                renderer.enabled = false;
                marks.Add(renderer);
            }
            var mark = marks[index];
            mark.sortingOrder = TelegraphOrder;
            return mark;
        }

        private void HideMarks()
        {
            foreach (var mark in marks)
                if (mark != null)
                    mark.enabled = false;
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            var r = degrees * Mathf.Deg2Rad;
            var c = Mathf.Cos(r);
            var s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
