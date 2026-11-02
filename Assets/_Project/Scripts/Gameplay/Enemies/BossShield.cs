using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Boss'un ön kalkanı (Lanetli Şövalye): kalkan kalkıkken (BossController.IsGuarding: kovalarken, kalkanı henüz
    /// fırlatmamışken) baktığı yönden gelen vuruşların yalnızca shieldPassThrough'u geçer, blok sesi çalar. Saldırırken,
    /// toparlanırken, yandan ve arkadan gelen vuruşlar ile süreli hasarlar tam işler.
    /// </summary>
    [RequireComponent(typeof(BossController))]
    public class BossShield : MonoBehaviour, IArmorFilter
    {
        private BossController boss;

        private BossController Boss => boss != null ? boss : boss = GetComponent<BossController>();

        /// <summary>Vuruş kalkanın önünden mi geliyor? hitDirection: saldırandan hedefe.</summary>
        public static bool IsFrontal(Vector2 hitDirection, Vector2 facing, float arc)
        {
            if (hitDirection.sqrMagnitude < 0.0001f || facing.sqrMagnitude < 0.0001f)
                return false;
            return Vector2.Angle(-hitDirection.normalized, facing) <= arc * 0.5f;
        }

        public DamageInfo Filter(DamageInfo hit)
        {
            var knight = Boss.Knight;
            if (hit.Kind != DamageKind.Hit || hit.Amount <= 0 || !Boss.IsGuarding ||
                !IsFrontal(hit.Direction, Boss.Facing, knight.shieldArc))
                return hit;
            SfxPlayer.Play(SfxId.Block, transform.position);
            return hit.With(Mathf.Max(1, Mathf.RoundToInt(hit.Amount * knight.shieldPassThrough)),
                hit.Knockback * knight.shieldPassThrough);
        }
    }
}
