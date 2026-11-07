using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Sabitleme (Sarmaşık takımı): süre boyunca düşman yürüyemez ama saldırabilir (ok atan atmaya devam eder). Yenisi
    /// birikmez, geç biteni tutulur. Sabitliyken ayaklarında sarmaşıklar döner (Sprites verilmişse).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Root : MonoBehaviour
    {
        public const float VinesFps = 12f;
        public const int VinesSortingOffset = 1;

        /// <summary>Ayaklara sarılan sarmaşıkların kareleri (oyuncunun EquipmentEffects'i verir; boşsa görünmez).</summary>
        public static Sprite[] VineFrames = new Sprite[0];
        public static Material VineMaterial;

        private float rootedUntil = float.NegativeInfinity;
        private SpriteRenderer vines;
        private float vineTime;

        public bool IsRooted => Time.time < rootedUntil;
        public float Remaining => Mathf.Max(0f, rootedUntil - Time.time);

        /// <summary>Canlıyı seconds boyunca sabitler (bileşeni yoksa ekler); ölüyse null.</summary>
        public static Root Apply(Health target, float seconds)
        {
            if (target == null || target.IsDead || seconds <= 0f)
                return null;
            var root = target.TryGetComponent(out Root existing) ? existing : target.gameObject.AddComponent<Root>();
            root.rootedUntil = Mathf.Max(root.rootedUntil, Time.time + seconds * StatusDuration.Scale(target, StatusKind.Root));
            root.ShowVines(true);
            return root;
        }

        public static bool IsRootedNow(Component target) =>
            target != null && target.TryGetComponent(out Root root) && root.IsRooted;

        /// <summary>Hız çarpanı: sabitliyse 0, değilse 1.</summary>
        public static float SpeedFactorOf(Component target) => IsRootedNow(target) ? 0f : 1f;

        /// <summary>Sabitlemeyi hemen bitirir (testler).</summary>
        public void EndNow()
        {
            rootedUntil = float.NegativeInfinity;
            ShowVines(false);
        }

        private void Update()
        {
            if (!IsRooted)
            {
                ShowVines(false);
                return;
            }
            if (vines == null || VineFrames.Length == 0)
                return;
            vineTime += Time.deltaTime;
            vines.sprite = VineFrames[Mathf.FloorToInt(vineTime * VinesFps) % VineFrames.Length];
        }

        private void OnDisable() => ShowVines(false);

        private void ShowVines(bool on)
        {
            if (!on)
            {
                if (vines != null)
                    vines.enabled = false;
                return;
            }
            if (VineFrames.Length == 0)
                return;
            if (vines == null)
            {
                var go = new GameObject("RootVines");
                go.transform.SetParent(transform, false);
                vines = go.AddComponent<SpriteRenderer>();
                if (VineMaterial != null)
                    vines.sharedMaterial = VineMaterial;
                var body = GetComponentInChildren<SpriteRenderer>();
                // Ayak hizası: gövde görselinin alt kenarı.
                if (body != null && body != vines)
                {
                    vines.sortingLayerID = body.sortingLayerID;
                    vines.sortingOrder = body.sortingOrder + VinesSortingOffset;
                    go.transform.position = new Vector3(body.bounds.center.x, body.bounds.min.y + 0.1f, transform.position.z);
                }
            }
            vineTime = 0f;
            vines.sprite = VineFrames[0];
            vines.enabled = true;
        }
    }
}
