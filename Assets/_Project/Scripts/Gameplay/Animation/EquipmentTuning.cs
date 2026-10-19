using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Animation
{
    /// <summary>
    /// Oyuncudaki kılıç ve kalkan ince ayarları (EquipmentAdjustments asset'i). EquipmentRig her karede bu ayarları
    /// soketin üstüne uygular; Inspector'dan değiştirilince hemen görünür (Play modunda da).
    /// </summary>
    [RequireComponent(typeof(EquipmentRig))]
    public class EquipmentTuning : MonoBehaviour
    {
        [SerializeField] private EquipmentAdjustments adjustments;

        public EquipmentAdjustments Adjustments => adjustments;

        public void Configure(EquipmentAdjustments settings) => adjustments = settings;
    }
}
