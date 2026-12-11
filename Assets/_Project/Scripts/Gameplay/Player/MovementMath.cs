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
        /// Hıza yumuşak geçiş (SHA-106): hedefe sabit ivmeyle yaklaşır. Hızlanırken accelSeconds'ta, dururken
        /// decelSeconds'ta tam hıza çıkar / sıfıra iner (fullSpeed'e göre); anında başlama ve durma robotik görünüyordu.
        /// </summary>
        public static Vector2 Approach(Vector2 current, Vector2 target, float fullSpeed, float accelSeconds,
            float decelSeconds, float deltaTime, bool snapTurn = false)
        {
            var stopping = target.sqrMagnitude < 0.0001f;
            // Keskin dönüş (SHA-199, telefon): yürürken yön anında yeni yöne geçer, yalnız hız büyüklüğü yumuşar.
            // Eski hız yeni yöne yavaşça bükülünce karakter buzda kayıyor gibiydi.
            if (snapTurn && !stopping && current.sqrMagnitude > 0.0001f)
                current = target.normalized * current.magnitude;
            var seconds = stopping ? decelSeconds : accelSeconds;
            if (seconds <= 0f || fullSpeed <= 0f)
                return target;
            // Tam hızdan hızlıysa (ör. takla sonu) aynı oranla yavaşlar.
            var rate = Mathf.Max(fullSpeed, current.magnitude) / seconds;
            return Vector2.MoveTowards(current, target, rate * deltaTime);
        }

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
