using UnityEngine.InputSystem;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Menülerin ortak tuşları, klavye ve kol birlikte:
    /// Back: pencereyi kapat / bir önceki ekrana dön (Esc, kolun B'si).
    /// Pause: duraklatma menüsü (Esc, kolun Start'ı).
    /// GameMenu: envanter / harita penceresi (kolun Select'i; klavyede Tab, I, M... GameMenu kendisi okur).
    /// Oyun sırasında B büyücünün Su elementidir: Back yalnız bir pencere açıkken anlam taşır, onu soran ekrandır.
    /// </summary>
    public static class UiInput
    {
        public static bool BackPressed
        {
            get
            {
                var keyboard = Keyboard.current;
                var pad = Gamepad.current;
                return (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                       (pad != null && pad.buttonEast.wasPressedThisFrame);
            }
        }

        public static bool PausePressed
        {
            get
            {
                var keyboard = Keyboard.current;
                var pad = Gamepad.current;
                return (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                       (pad != null && pad.startButton.wasPressedThisFrame);
            }
        }

        public static bool GameMenuPressed
        {
            get
            {
                var pad = Gamepad.current;
                return pad != null && pad.selectButton.wasPressedThisFrame;
            }
        }

        /// <summary>Onay: Enter, Boşluk ya da kolun A'sı.</summary>
        public static bool SubmitPressed
        {
            get
            {
                var keyboard = Keyboard.current;
                var pad = Gamepad.current;
                return (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) ||
                       (pad != null && pad.buttonSouth.wasPressedThisFrame);
            }
        }
    }
}
