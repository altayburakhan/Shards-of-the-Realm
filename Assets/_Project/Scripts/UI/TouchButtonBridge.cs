using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ekrandaki tuşun basılışını aynı karede TouchInput'a yazar (aynı nesnedeki OnScreenButton sanal gamepad'e basar,
    /// ama Input System onu bir kare sonra işler). PlayerInputReader telefonda buradan okur.
    /// </summary>
    public class TouchButtonBridge : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private string controlPath;
        private string registeredPath;

        public void Configure(string path)
        {
            if (isActiveAndEnabled && path != registeredPath)
            {
                Release();
                TouchInput.Unregister(registeredPath);
                TouchInput.Register(registeredPath = path);
            }
            controlPath = path;
        }

        private void OnEnable()
        {
            registeredPath = controlPath;
            TouchInput.Register(registeredPath);
        }

        private void OnDisable()
        {
            Release();
            TouchInput.Unregister(registeredPath);
            registeredPath = null;
        }

        public void OnPointerDown(PointerEventData eventData) => TouchInput.SetButton(registeredPath, true);

        public void OnPointerUp(PointerEventData eventData) => TouchInput.SetButton(registeredPath, false);

        private void Release() => TouchInput.SetButton(registeredPath, false);
    }
}
