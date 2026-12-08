using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Dokunmayı yalnızca dikdörtgenin içindeki dairede kabul eder: yuvarlak düğmenin köşeleri komşu düğmeleri yutmasın.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CircleHitArea : MonoBehaviour, ICanvasRaycastFilter
    {
        /// <summary>Yarıçapın dikdörtgenin kısa kenarının yarısına oranı.</summary>
        public float radiusScale = 0.95f;

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, eventCamera, out var local))
                return false;
            var radius = Mathf.Min(rect.rect.width, rect.rect.height) * 0.5f * radiusScale;
            return (local - rect.rect.center).sqrMagnitude <= radius * radius;
        }
    }
}
