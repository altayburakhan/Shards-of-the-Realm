using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Animation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// Oyuncunun kılıç/kalkanının beklenen yeri: soket + elle yapılan ince ayar (EquipmentAdjustments). Testler ayarları
    /// hesaba katar; ayar değişince kırılmaz, ama rig ayarı ya da soketi yanlış uygularsa yakalanır.
    /// </summary>
    public static class RigExpectation
    {
        public static EquipmentAdjustments.Adjustment TweakFor(GameObject player, SocketFrame frame)
        {
            var tuning = player.GetComponent<EquipmentTuning>();
            var settings = tuning != null ? tuning.Adjustments : null;
            return settings != null ? settings.Resolve(frame.direction, frame.pose) : EquipmentAdjustments.Adjustment.None;
        }

        /// <summary>Kabza: soket + ince ayar; el maskesi güncelse yumruğun ortası (EquipmentRig.GripPoint).</summary>
        public static Vector3 WeaponPivot(GameObject player, CharacterSockets sockets, SocketFrame frame) =>
            sockets.ToLocal(player.GetComponent<EquipmentRig>().GripPoint(frame, TweakFor(player, frame).weaponOffset));

        /// <summary>Kalkanın bu karede görünen yüzünün resim adı (ör. "iron_shield_south").</summary>
        public static string ShieldSprite(GameObject player, string shieldId, SocketFrame frame)
        {
            var tweak = TweakFor(player, frame);
            var view = tweak.shieldView >= 0 ? tweak.shieldView : frame.shieldView;
            return $"{shieldId}_{EquipmentBuilder.ShieldViewNames[view]}";
        }
    }
}
