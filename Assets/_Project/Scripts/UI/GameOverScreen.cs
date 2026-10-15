using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Oyuncu ölünce "Öldün" panelini açar; R (veya gamepad Start) ile sahneyi baştan yükler.
    /// </summary>
    public class GameOverScreen : MonoBehaviour
    {
        [SerializeField] private Health target;
        [SerializeField] private GameObject panel;

        private InputAction restartAction;

        public bool IsShown => panel != null && panel.activeSelf;

        public static InputAction CreateRestartAction()
        {
            var action = new InputAction("Restart", InputActionType.Button);
            action.AddBinding("<Keyboard>/r");
            action.AddBinding("<Gamepad>/start");
            return action;
        }

        public void Bind(Health health, GameObject panelRoot)
        {
            if (isActiveAndEnabled && target != null)
                target.Died -= Show;

            target = health;
            panel = panelRoot;
            Hide();

            if (isActiveAndEnabled && target != null)
                target.Died += Show;
        }

        public void Show()
        {
            if (panel != null)
                panel.SetActive(true);
        }

        public void Hide()
        {
            if (panel != null)
                panel.SetActive(false);
        }

        private void Awake()
        {
            restartAction = CreateRestartAction();
            Hide();
        }

        private void OnEnable()
        {
            restartAction.Enable();
            if (target != null)
                target.Died += Show;
        }

        private void OnDisable()
        {
            restartAction.Disable();
            if (target != null)
                target.Died -= Show;
        }

        private void OnDestroy() => restartAction.Dispose();

        private void Update()
        {
            if (IsShown && restartAction.WasPressedThisFrame())
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
