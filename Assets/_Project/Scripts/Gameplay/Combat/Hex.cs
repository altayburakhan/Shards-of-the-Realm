using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Süreli lanet (Lanetli Şövalye'nin Lanetli Kılıç Yağmuru): süresince alınan vuruş hasarı Bonus kadar artar. Yeniden
    /// lanetlenince süre baştan başlar (birikmez). Süreli hasarlar (zehir, yanma...) etkilenmez.
    /// </summary>
    public class Hex : MonoBehaviour, IIncomingDamageFilter
    {
        /// <summary>Başın üstündeki lanet simgesinin baştan yüksekliği (birim).</summary>
        public const float VisualHeadroom = 0.1f;

        private float remaining;
        private GameObject visual;

        public float Bonus { get; private set; }
        public float Remaining => remaining;
        public bool IsActive => remaining > 0f;

        /// <summary>
        /// target'ı seconds boyunca lanetler (bileşen yoksa eklenir). skulls verilirse lanet sürdükçe başının üstünde
        /// döngüyle oynar (ör. Lanetli Şövalye'nin kafatasları).
        /// </summary>
        public static Hex Apply(GameObject target, float seconds, float bonus, Sprite[] skulls = null, float skullFps = 10f,
            Material material = null)
        {
            if (target == null || seconds <= 0f || bonus <= 0f)
                return null;
            if (!target.TryGetComponent(out Hex hex))
                hex = target.AddComponent<Hex>();
            hex.remaining = Mathf.Max(hex.remaining, seconds);
            hex.Bonus = bonus;
            if (skulls != null && skulls.Length > 0)
                hex.ShowVisual(skulls, skullFps, material);
            return hex;
        }

        public bool HasVisual => visual != null;

        private void ShowVisual(Sprite[] skulls, float fps, Material material)
        {
            if (visual != null)
                Remove(visual);
            var top = transform.position.y + 1f;
            var body = GetComponentInChildren<SpriteRenderer>();
            if (body != null && body.sprite != null)
                top = body.bounds.max.y;
            var height = skulls[0].bounds.size.y;
            var flipbook = Equipment.EffectFlipbook.PlayLoop(skulls, transform, fps, remaining, material, 30);
            if (flipbook == null)
                return;
            visual = flipbook.gameObject;
            visual.transform.position = new Vector3(transform.position.x, top + VisualHeadroom + height * 0.25f, transform.position.z);
        }

        private static void Remove(GameObject go)
        {
            if (Application.isPlaying)
                Destroy(go);
            else
                DestroyImmediate(go);
        }

        /// <summary>Lanetliyken vuruşun hasarı (yukarı yuvarlanır).</summary>
        public static int Amplify(int amount, float bonus) => Mathf.CeilToInt(amount * (1f + Mathf.Max(0f, bonus)) - 0.0001f);

        public DamageInfo Filter(DamageInfo hit)
        {
            if (!IsActive || hit.Kind != DamageKind.Hit || hit.Amount <= 0)
                return hit;
            return hit.With(Amplify(hit.Amount, Bonus), hit.Knockback);
        }

        /// <summary>Zamanı ilerletir (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime)
        {
            remaining = Mathf.Max(0f, remaining - deltaTime);
            if (remaining <= 0f && visual != null)
                Remove(visual);
        }

        public void Clear()
        {
            remaining = 0f;
            if (visual != null)
                Remove(visual);
        }

        private void Update() => Tick(Time.deltaTime);
    }
}
