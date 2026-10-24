using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Bütün arayüz düğmelerinin sesi tek yerden: fare tıklanabilir bir düğmenin üstüne gelince hafif bir tık, basınca
    /// tıklama ("Back" adlı Geri düğmelerinde geri sesi). Düğmeler sonradan kurulsa da (kartlar, pencereler) duyulur;
    /// tek tek düğmeye bileşen eklemek gerekmez. Satın alma, seçim gibi özel sesleri ekranlar kendisi çalar.
    /// </summary>
    public class UiSfx : MonoBehaviour
    {
        public const string BackButtonName = "Back";

        private readonly List<RaycastResult> results = new List<RaycastResult>();
        private PointerEventData pointer;
        private Selectable hovered;

        /// <summary>Basılan düğmenin sesi: Geri düğmesinde geri, diğerlerinde tıklama.</summary>
        public static SfxId ClickSound(Selectable target) =>
            target != null && target.name == BackButtonName ? SfxId.UiBack : SfxId.UiClick;

        private void Update()
        {
            var events = EventSystem.current;
            var mouse = Mouse.current;
            if (events == null || mouse == null)
                return;

            var target = Hovered(events, mouse.position.ReadValue());
            if (target != hovered)
            {
                hovered = target;
                if (target != null)
                    SfxPlayer.Play(SfxId.UiHover);
            }
            if (target != null && mouse.leftButton.wasPressedThisFrame)
                SfxPlayer.Play(ClickSound(target));
        }

        /// <summary>Farenin altındaki en üstteki tıklanabilir düğme (yoksa null).</summary>
        private Selectable Hovered(EventSystem events, Vector2 position)
        {
            pointer ??= new PointerEventData(events);
            pointer.position = position;
            results.Clear();
            events.RaycastAll(pointer, results);
            if (results.Count == 0)
                return null;
            var selectable = results[0].gameObject.GetComponentInParent<Selectable>();
            return selectable != null && selectable.IsInteractable() && selectable.isActiveAndEnabled ? selectable : null;
        }
    }
}
