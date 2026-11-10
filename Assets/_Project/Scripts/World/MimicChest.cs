using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Mimik sandık: normal sandık gibi görünür; açılmak istenince (oyuncu değince) açılmaz, yerinde mimik düşmanı canlanır
    /// ve oyuncuyu kovalar, sandık gizlenir. Mimik ölünce sandık onun öldüğü yerde belirir ve açılır (altın ve yükseltme
    /// seçimi normal sandıktaki gibi). Chest.Open önce TryReveal'i sorar.
    /// </summary>
    [RequireComponent(typeof(Chest))]
    public class MimicChest : MonoBehaviour
    {
        [SerializeField] private GameObject mimicPrefab;

        public bool IsRevealed { get; private set; }
        public EnemyController Mimic { get; private set; }
        /// <summary>Canlanan mimiğin yol bulması (SpawnDirector verir).</summary>
        public INavigationProvider Navigation { get; set; }
        public GameObject MimicPrefab => mimicPrefab;

        public void Configure(GameObject prefab) => mimicPrefab = prefab;

        /// <summary>Herhangi bir mimik canlandı (keşif ipucu).</summary>
        public static event System.Action<MimicChest> AnyRevealed;

        /// <summary>İlk açılma isteğinde mimiği canlandırır ve true döner (sandık açılmaz); sonra false.</summary>
        public bool TryReveal()
        {
            if (IsRevealed || mimicPrefab == null)
                return false;
            IsRevealed = true;
            var instance = Instantiate(mimicPrefab, transform.position, Quaternion.identity, transform.parent);
            instance.SetActive(true);
            Mimic = instance.GetComponent<EnemyController>();
            if (Mimic != null)
            {
                Mimic.Navigation = Navigation;
                Mimic.Hunt();
            }
            if (instance.TryGetComponent(out Health health))
                health.Died += OnMimicDied;
            SfxPlayer.Play(SfxId.ChestOpen, transform.position);
            SetVisible(false);
            AnyRevealed?.Invoke(this);
            return true;
        }

        private void OnMimicDied()
        {
            if (this == null)
                return;
            // Ödül mimiğin öldüğü yerde: orası yürünebilir.
            if (Mimic != null)
                transform.position = Mimic.transform.position;
            SetVisible(true);
            GetComponent<Chest>().Open();
        }

        private void SetVisible(bool visible)
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                renderer.enabled = visible;
            foreach (var light in GetComponentsInChildren<UnityEngine.Rendering.Universal.Light2D>(true))
                light.enabled = visible;
            GetComponent<Collider2D>().enabled = visible;
        }
    }
}
