using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Giysi etkileri testleri: oyuncuya WearEffects (EditMode'da Awake elle), sabit saat ve zar.</summary>
    public abstract class WearTestBase : EquipmentEffectTestBase
    {
        protected float now;

        protected WearEffects Wear(GameObject player)
        {
            var wear = player.GetComponent<WearEffects>() ?? player.AddComponent<WearEffects>();
            typeof(WearEffects).GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(wear, null);
            wear.Clock = () => now;
            wear.Roll = () => 0f;
            return wear;
        }

        protected static object Invoke(WearEffects wear, string method, params object[] args) =>
            typeof(WearEffects).GetMethod(method, System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(wear, args);
    }
}
