using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Hiçlik takımı: Hiçlik Kılıcı (maviden itibaren) her N. isabetli savurmada vurduğu düşmanın üstünde bir yarık açar;
    /// yarık çevresindeki düşmanları kendine çeker, turuncuda kapanırken çevresine hasar verir. Mordan itibaren Z ile imlece
    /// doğru ışınlanılır (duvarın önünde durur). Hiçlik Kalkanı'yla her N başarılı blokta çevredeki düşmanlar bir süre
    /// oyuncuya çekilir. Takımda yarığın çektiği her düşman süreli geçici kalkan puanı verir: gelen hasarı önce o karşılar.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Yarığın çekişi (sn) ve kapanması (açıldıktan sonra, sn).</summary>
        public const float RiftPullSeconds = 0.5f;
        public const float RiftCloseDelay = 0.6f;
        public const float RiftFps = 12f;
        /// <summary>Işınlanma (Z): bekleme (sn), oyuncunun duvara yaklaşabildiği pay (birim).</summary>
        public const float VoidStepCooldown = 5f;
        public const float VoidStepRadius = 0.25f;
        public const float VoidStepFps = 16f;
        /// <summary>Kalkanın çekişinin hızı (birim/sn) ve oyuncuya en fazla yaklaşma (birim).</summary>
        public const float BlockPullSpeed = 2f;
        public const float BlockPullStop = 0.8f;
        /// <summary>Geçici kalkan puanlarının süresi (sn).</summary>
        public const float ShieldPointSeconds = 10f;

        [Tooltip("Hiçlik yarığının kareleri (bir kez: açılır, çeker, kapanır; çapa ortada).")]
        [SerializeField] private Sprite[] riftFrames = new Sprite[0];
        [Tooltip("Işınlanmanın kareleri (çıkış ve varış yerinde oynar; çapa ortada).")]
        [SerializeField] private Sprite[] voidStepFrames = new Sprite[0];

        private static readonly RaycastHit2D[] StepHits = new RaycastHit2D[16];
        private static readonly ContactFilter2D SolidOnly = new ContactFilter2D { useTriggers = false };

        private readonly List<(int amount, float until)> shieldPoints = new List<(int amount, float until)>();
        private readonly List<(Vector2 at, float when, float radius, int damage)> closingRifts =
            new List<(Vector2 at, float when, float radius, int damage)>();
        private int swingCount;
        private int countedSwing = -1;
        private int riftHits;
        private int voidBlocks;

        public Sprite[] RiftFrames => riftFrames;
        public Sprite[] VoidStepFrames => voidStepFrames;

        public void SetVoidFrames(Sprite[] rift, Sprite[] step)
        {
            riftFrames = rift ?? new Sprite[0];
            voidStepFrames = step ?? new Sprite[0];
        }

        /// <summary>Süresi geçmemiş geçici kalkan puanları.</summary>
        public int ShieldPoints
        {
            get
            {
                var total = 0;
                foreach (var (amount, until) in shieldPoints)
                    if (Time.time < until)
                        total += amount;
                return total;
            }
        }

        /// <summary>seconds sürecek geçici kalkan puanı ekler; cap > 0 ise toplam bunu geçmez.</summary>
        public void AddShieldPoints(int amount, float seconds = ShieldPointSeconds, int cap = 0)
        {
            if (cap > 0)
                amount = Mathf.Min(amount, cap - ShieldPoints);
            if (amount > 0 && seconds > 0f)
                shieldPoints.Add((amount, Time.time + seconds));
        }

        /// <summary>Gelen hasarı önce geçici kalkan puanları karşılar (önce bitecek olan harcanır). Kalan hasarı döner.</summary>
        public int AbsorbWithShieldPoints(int damage)
        {
            shieldPoints.RemoveAll(p => Time.time >= p.until);
            shieldPoints.Sort((a, b) => a.until.CompareTo(b.until));
            for (var i = 0; i < shieldPoints.Count && damage > 0; i++)
            {
                var (amount, until) = shieldPoints[i];
                var used = Mathf.Min(amount, damage);
                damage -= used;
                shieldPoints[i] = (amount - used, until);
            }
            shieldPoints.RemoveAll(p => p.amount <= 0);
            return damage;
        }

        /// <summary>Yeni savurma (isabetleri savurma başına sayılır).</summary>
        private void VoidOnAttack(int streak) => swingCount++;

        private void VoidOnHit(Health target)
        {
            var every = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.RiftEveryHits));
            if (every <= 0 || countedSwing == swingCount)
                return;
            countedSwing = swingCount;
            riftHits++;
            if (riftHits % every == 0)
                OpenRift(target.transform.position);
        }

        /// <summary>
        /// Hiçlik yarığı: yarıçaptaki düşmanlar yarığa çekilir (takımda her biri geçici kalkan puanı verir); turuncuda yarık
        /// kapanırken çevresine hasar verir. Çekilen düşman sayısını döner.
        /// </summary>
        public int OpenRift(Vector2 at)
        {
            var radius = Equipment.Effect(EquipmentEffect.RiftRadius);
            if (radius <= 0f)
                return 0;
            MeleeHitScanner.FindTargets(at, Vector2.right, radius, 360f, Faction.Enemy, targets);
            var pulled = 0;
            foreach (var target in targets)
            {
                var distance = Vector2.Distance(target.transform.position, at);
                if (Pull.Apply(target, at, RiftPullSeconds, Mathf.Max(1f, distance / RiftPullSeconds), 0.2f) != null)
                    pulled++;
            }
            AddShieldPoints(pulled * Mathf.RoundToInt(Equipment.SetEffect(EquipmentEffect.SetShieldPerPull)));
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.RiftCloseDamage));
            if (damage > 0)
                closingRifts.Add((at, Time.time + RiftCloseDelay, radius, damage));
            SfxPlayer.Play(SfxId.VoidRift, at);
            if (riftFrames.Length > 0)
                EffectFlipbook.Play(riftFrames, at, 0f, RiftFps, EffectMaterial, EquipmentVfx.SortingOrder);
            return pulled;
        }

        /// <summary>Kapanma zamanı gelen yarıklar çevresine vurur (Update'ten; testlerde elle çağrılabilir).</summary>
        public int CloseDueRifts()
        {
            var closed = 0;
            for (var i = closingRifts.Count - 1; i >= 0; i--)
            {
                var (at, when, radius, damage) = closingRifts[i];
                if (Time.time < when)
                    continue;
                closingRifts.RemoveAt(i);
                closed++;
                MeleeHitScanner.FindTargets(at, Vector2.right, radius, 360f, Faction.Enemy, targets);
                foreach (var target in targets)
                    target.TakeDamage(new DamageInfo(damage, (Vector2)target.transform.position - at, 0f, gameObject));
            }
            return closed;
        }

        /// <summary>Kapanmayı bekleyen yarıkları hemen kapatır (testler).</summary>
        public int CloseRiftsNow()
        {
            for (var i = 0; i < closingRifts.Count; i++)
                closingRifts[i] = (closingRifts[i].at, float.NegativeInfinity, closingRifts[i].radius, closingRifts[i].damage);
            return CloseDueRifts();
        }

        /// <summary>Işınlanma (Z): nişan yönünde VoidStepDistance kadar; duvara çarparsa önünde durur. Varış yerini döner.</summary>
        public Vector2 VoidStep(Vector2 aim)
        {
            var origin = (Vector2)transform.position;
            var distance = Equipment.Effect(EquipmentEffect.VoidStepDistance);
            if (distance <= 0f)
                return origin;
            var direction = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
            // Telefonda (SHA-229) ışınlanma yok: o mesafedeki düşmanlar hiçlikten oyuncunun önüne çekilir.
            if (Core.MobileTuning.Active)
            {
                MeleeHitScanner.FindTargets(origin, Vector2.right, distance, 360f, Faction.Enemy, targets);
                foreach (var target in targets.ToArray())
                {
                    var away = Vector2.Distance(target.transform.position, origin);
                    if (LineOfSight.IsClear(origin, target.transform.position, target.transform))
                        Pull.Apply(target, origin, RiftPullSeconds, Mathf.Max(1f, away / RiftPullSeconds), 0.8f);
                }
                if (voidStepFrames.Length > 0)
                    EffectFlipbook.Play(voidStepFrames, origin, 0f, VoidStepFps, EffectMaterial, EquipmentVfx.SortingOrder);
                SfxPlayer.Play(SfxId.VoidRift, origin);
                return origin;
            }
            var destination = origin + direction * ClearDistance(origin, direction, distance);
            if (voidStepFrames.Length > 0)
                EffectFlipbook.Play(voidStepFrames, origin, 0f, VoidStepFps, EffectMaterial, EquipmentVfx.SortingOrder);
            if (TryGetComponent(out Rigidbody2D body))
                body.position = destination;
            transform.position = new Vector3(destination.x, destination.y, transform.position.z);
            if (voidStepFrames.Length > 0)
                EffectFlipbook.Play(voidStepFrames, destination, 0f, VoidStepFps, EffectMaterial, EquipmentVfx.SortingOrder);
            SfxPlayer.Play(SfxId.VoidStep, destination);
            return destination;
        }

        /// <summary>Oyuncunun direction yönünde duvara (katı, sabit engel) çarpmadan gidebileceği mesafe (en fazla distance).</summary>
        private float ClearDistance(Vector2 origin, Vector2 direction, float distance)
        {
            var reach = distance;
            var count = Physics2D.CircleCast(origin, VoidStepRadius, direction, SolidOnly, StepHits, distance);
            for (var i = 0; i < count; i++)
            {
                var collider = StepHits[i].collider;
                if (collider == null || collider.transform.IsChildOf(transform) || !LineOfSight.Blocks(collider))
                    continue;
                reach = Mathf.Min(reach, Mathf.Max(0f, StepHits[i].distance - 0.05f));
            }
            return reach;
        }

        /// <summary>Hiçlik Kalkanı: her N başarılı blokta çevredeki düşmanlar bir süre oyuncuya çekilir. Çekilen sayısını döner.</summary>
        private int VoidOnBlock()
        {
            var every = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.BlockPullEvery));
            if (every <= 0)
                return 0;
            voidBlocks++;
            if (voidBlocks % every != 0)
                return 0;
            var origin = (Vector2)transform.position;
            MeleeHitScanner.FindTargets(origin, Vector2.right, Equipment.Effect(EquipmentEffect.BlockPullRadius), 360f,
                Faction.Enemy, targets);
            var seconds = Equipment.Effect(EquipmentEffect.BlockPullSeconds);
            var pulled = 0;
            foreach (var target in targets)
            {
                if (Pull.Apply(target, origin, seconds, BlockPullSpeed, BlockPullStop) != null)
                    pulled++;
            }
            SfxPlayer.Play(SfxId.VoidRift, origin);
            if (riftFrames.Length > 0)
                EffectFlipbook.Play(riftFrames, origin, 0f, RiftFps, EffectMaterial, EquipmentVfx.SortingOrder);
            return pulled;
        }
    }
}
