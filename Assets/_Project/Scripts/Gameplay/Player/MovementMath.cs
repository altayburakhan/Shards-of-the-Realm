using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Hareket hesapları. Unity bileşenlerinden bağımsız olduğu için
    /// EditMode testleriyle kolayca test edilir.
    /// </summary>
    public static class MovementMath
    {
        public const float DefaultDeadZone = 0.1f;

        /// <summary>
        /// Girişi hıza çevirir. Çapraz hareket düz hareketten hızlı olmaz,
        /// analog çubuğun yarım basılması yarım hız verir.
        /// </summary>
        public static Vector2 ComputeVelocity(Vector2 input, float speed, float deadZone = DefaultDeadZone)
        {
            if (input.sqrMagnitude < deadZone * deadZone)
                return Vector2.zero;

            return Vector2.ClampMagnitude(input, 1f) * speed;
        }

        /// <summary>
        /// Oyuncunun baktığı yönü günceller. Giriş yoksa son yön korunur.
        /// </summary>
        public static Vector2 UpdateFacing(Vector2 currentFacing, Vector2 input, float deadZone = DefaultDeadZone)
        {
            if (input.sqrMagnitude < deadZone * deadZone)
                return currentFacing;

            return input.normalized;
        }
    }
}
