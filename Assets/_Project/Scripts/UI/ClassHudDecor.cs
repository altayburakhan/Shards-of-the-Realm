using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kırık Hilal HUD'un sınıf süsü (SHA-40): sahnede kurulu gövde (hud_wings) savaşçınınkidir (yaslanmış kılıç ve
    /// kalkan). Oyuncu büyücüyse sahne yüklenince gövdenin resmi Resources/Hud/hud_wings_mage ile değişir (kristal asa ve
    /// büyü kitabı; Tools/ui_art/hud_shard_art.py class_wings('mage')). Sahne kurulumuna dokunmaz.
    /// </summary>
    public static class ClassHudDecor
    {
        public const string MageWingsResource = "Hud/hud_wings_mage";
        public const string WingsObjectName = "HudWings";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Apply();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Apply();

        /// <summary>Büyücüyse HUD gövdesini büyücününkiyle değiştirir; değiştirdiyse true.</summary>
        public static bool Apply()
        {
            var caster = Object.FindAnyObjectByType<MageCasting>();
            var hud = Object.FindAnyObjectByType<PlayerHud>(FindObjectsInactive.Include);
            if (caster == null || !caster.enabled || hud == null)
                return false;
            var panel = hud.transform.parent;
            var wings = panel != null ? panel.Find(WingsObjectName) : null;
            if (wings == null || !wings.TryGetComponent(out Image image))
                return false;
            var sprite = Resources.Load<Sprite>(MageWingsResource);
            if (sprite == null)
                return false;
            image.sprite = sprite;
            return true;
        }
    }
}
