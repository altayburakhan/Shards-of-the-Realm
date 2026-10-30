using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Kalkanlı asker: baktığı yönden (FrontArc içinde) gelen vuruşları kalkanla karşılar; hasarın yalnızca PassThrough'u
    /// geçer, geri itme de o kadar azalır, blok sesi çalar. Mızrakla dürttükten sonra (toparlanma) kalkan açıktır.
    /// Yandan ve arkadan gelen vuruşlar ile süreli hasarlar (zehir, yanma...) tam işler.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemyShield : MonoBehaviour, IArmorFilter
    {
        /// <summary>Kalkanın kapladığı açı (derece, baktığı yönün iki yanına yarısı).</summary>
        public const float FrontArc = 140f;
        public const float PassThrough = 0.2f;

        private EnemyController controller;

        private EnemyController Controller => controller != null ? controller : controller = GetComponent<EnemyController>();

        /// <summary>Kalkan kalkık mı? Saldırının toparlanmasında ve ölüyken değil.</summary>
        public bool IsGuarding => Controller.State != EnemyState.Recover && Controller.State != EnemyState.Dead;

        /// <summary>Vuruş kalkanın önünden mi geliyor? hitDirection: saldırandan hedefe; facing: kalkanın baktığı yön.</summary>
        public static bool IsFrontal(Vector2 hitDirection, Vector2 facing)
        {
            if (hitDirection.sqrMagnitude < 0.0001f || facing.sqrMagnitude < 0.0001f)
                return false;
            // Saldıran, vuruş yönünün tersinde durur.
            var toAttacker = -hitDirection.normalized;
            return Vector2.Angle(toAttacker, facing) <= FrontArc * 0.5f;
        }

        public DamageInfo Filter(DamageInfo hit)
        {
            if (hit.Kind != DamageKind.Hit || hit.Amount <= 0 || !IsGuarding || !IsFrontal(hit.Direction, Controller.Facing))
                return hit;
            SfxPlayer.Play(SfxId.Block, transform.position);
            return hit.With(Mathf.Max(1, Mathf.RoundToInt(hit.Amount * PassThrough)), hit.Knockback * PassThrough);
        }
    }
}
