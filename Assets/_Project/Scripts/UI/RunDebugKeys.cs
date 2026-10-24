using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Yalnızca editörde ve geliştirme build'inde çalışan kısayollar. F9: doğrudan boss odasına geç.
    /// F8: odadaki elit olmayan düşmanları sırayla ateş, su, hava, toprak eliti yap.
    /// F7: run'a 10 altın ekle (riskte). F6: riskteki altını güvenceye al (ölüm meleği yerine).
    /// </summary>
    public class RunDebugKeys : MonoBehaviour
    {
        [SerializeField] private DungeonRun run;

        public const int DebugGold = 10;

        public static bool IsEnabled => Application.isEditor || Debug.isDebugBuild;

        public void Bind(DungeonRun dungeonRun) => run = dungeonRun;

        private void Update()
        {
            if (!IsEnabled || run == null)
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame && run.SkipToBossRoom())
                Debug.Log("[Debug] F9: boss odasına geçiliyor");
            if (keyboard != null && keyboard.f8Key.wasPressedThisFrame && run.SpawnDirector != null)
                Debug.Log($"[Debug] F8: {run.SpawnDirector.MakeAllElite()} düşman elit yapıldı");
            if (keyboard != null && run.TryGetComponent(out RunGoldKeeper gold))
            {
                if (keyboard.f7Key.wasPressedThisFrame)
                    gold.Add(DebugGold);
                if (keyboard.f6Key.wasPressedThisFrame)
                    Debug.Log($"[Debug] F6: {gold.SecureAll()} altın güvenceye alındı");
            }
        }
    }
}
