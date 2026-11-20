using System.Collections;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Koşu başında seçili alt sınıf takımının üretilmiş parçalarını takar (SHA-98): PlayerEquipment başlangıç takımını
    /// taktıktan bir kare sonra, üretilmiş yuvalarda Tahta'nın yerine geçer. Zindanda da Sandbox'ta da (oyuncu olan her
    /// sahnede) çalışır.
    /// </summary>
    public class CraftedLoadout : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        private static void Attach()
        {
            var equipment = FindFirstObjectByType<PlayerEquipment>();
            if (equipment != null && equipment.GetComponent<CraftedLoadout>() == null)
                equipment.gameObject.AddComponent<CraftedLoadout>();
        }

        private IEnumerator Start()
        {
            yield return null;
            Apply();
        }

        /// <summary>Takar; takılan parça sayısı.</summary>
        public int Apply()
        {
            if (!TryGetComponent(out PlayerEquipment equipment))
                return 0;
            var classId = TryGetComponent(out PlayerUpgrades upgrades) ? upgrades.ClassId : Core.PlayerClasses.Selected;
            var data = ProgressStore.Load();
            var kit = CraftedGear.ActiveKit(data, classId);
            var count = 0;
            foreach (var piece in CraftedGear.PiecesOf(kit))
            {
                var level = CraftedGear.LevelOf(data, piece);
                var item = CraftedGear.CreateItem(piece, level);
                if (item == null)
                    continue;
                equipment.Equip(item, CraftedGear.TierOf(level));
                count++;
            }
            return count;
        }
    }
}
