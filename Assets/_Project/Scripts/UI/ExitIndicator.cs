using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Çıkış açıkken (tüm düşmanlar ya da boss ölünce) ve ekranda görünmüyorken ekranın kenarında çıkışı gösteren ok.
    /// Ok ekranın ortasından çıkışa giden çizginin kenarı kestiği yerde durur, çıkışa döner ve hafifçe ileri geri oynar.
    /// </summary>
    public class ExitIndicator : MonoBehaviour
    {
        /// <summary>Okun ekran kenarından uzaklığı (tuval pikseli).</summary>
        public const float EdgeMargin = 22f;
        private const float BobDistance = 3f;
        private const float BobSpeed = 6f;

        [SerializeField] private DungeonRun run;
        [SerializeField] private RectTransform arrow;

        private Camera view;

        public bool IsShowing => arrow != null && arrow.gameObject.activeSelf;

        public void Bind(DungeonRun dungeonRun, RectTransform arrowRect)
        {
            run = dungeonRun;
            arrow = arrowRect;
            if (arrow != null)
                arrow.gameObject.SetActive(false);
        }

        /// <summary>
        /// Çıkışın ekrandaki yeri (viewport, 0..1) kenar payının dışındaysa okun yerini (yine viewport) ve açısını verir.
        /// Ok, ekran ortasından çıkışa giden çizgi üzerinde, payın içindeki dikdörtgenin kenarında durur.
        /// Çıkış ekrandaysa false.
        /// </summary>
        public static bool TryPlaceOnEdge(Vector2 viewport, Vector2 margin, out Vector2 edge, out float angle)
        {
            var offset = viewport - new Vector2(0.5f, 0.5f);
            var halfX = 0.5f - margin.x;
            var halfY = 0.5f - margin.y;
            var scale = Mathf.Min(
                Mathf.Abs(offset.x) > 1e-5f ? halfX / Mathf.Abs(offset.x) : float.PositiveInfinity,
                Mathf.Abs(offset.y) > 1e-5f ? halfY / Mathf.Abs(offset.y) : float.PositiveInfinity);

            angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            if (scale >= 1f)
            {
                edge = viewport;
                return false;
            }

            edge = new Vector2(0.5f, 0.5f) + offset * scale;
            return true;
        }

        private void LateUpdate()
        {
            if (arrow == null)
                return;

            var place = Vector2.zero;
            var angle = 0f;
            var show = ExitOpen() && FindView() && TryPlaceOnEdge(view.WorldToViewportPoint(run.Level.Exit.transform.position),
                MarginInViewport(), out place, out angle);

            if (arrow.gameObject.activeSelf != show)
                arrow.gameObject.SetActive(show);
            if (!show)
                return;

            arrow.anchorMin = arrow.anchorMax = place;
            var direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            arrow.anchoredPosition = direction * (Mathf.Sin(Time.unscaledTime * BobSpeed) * BobDistance);
            arrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private bool ExitOpen()
        {
            var exit = run != null && run.Level != null ? run.Level.Exit : null;
            return exit != null && !exit.IsLocked && !exit.IsActivated && !run.IsRunOver;
        }

        private bool FindView()
        {
            if (view == null)
                view = Camera.main;
            return view != null;
        }

        private Vector2 MarginInViewport()
        {
            var size = arrow.parent is RectTransform parent ? parent.rect.size : new Vector2(Screen.width, Screen.height);
            return new Vector2(size.x > 0f ? EdgeMargin / size.x : 0f, size.y > 0f ? EdgeMargin / size.y : 0f);
        }
    }
}
