using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kolla (ve ok tuşlarıyla) bütün menülerde gezinme, ekranlara tek tek dokunmadan:
    /// - Kol ya da ok tuşu kullanılınca, seçili bir şey yoksa ekrandaki en üst-soldaki erişilebilir düğme seçilir.
    ///   Erişilebilir: ortasına ışın atınca ilk o (ya da çocuğu) çıkıyor; açık bir pencerenin perdesinin altındaki
    ///   düğmeler sayılmaz. Gezinme perdenin altına kaçarsa seçim bir önceki düğmede kalır.
    /// - Seçilen öğeye "fare üstüne geldi" iletilir: düğme parıltıları, ipuçları, sınıf açıklaması fareyle aynı çalışır.
    /// - Seçili öğenin çevresinde altın köşeli seçim imleci (SelectionCursor) durur; kaydırılan listelerde görünür
    ///   kalacak kadar kaydırılır.
    /// - Fare kıpırdayınca kol kipi kapanır: imleç gizlenir, iletilen "üstüne gelme" geri alınır.
    /// - Oyun akarken (oyuncu var ve oyun durmamış) seçim temizlenir: kolun A'sı (takla) HUD düğmesine basmasın.
    /// Telefonda kapalı.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GamepadNavigator : MonoBehaviour
    {
        public const float StickThreshold = 0.5f;
        public const float MouseWakeDistance = 4f;
        private const float RecheckSeconds = 0.2f;

        public static GamepadNavigator Instance { get; private set; }

        /// <summary>Kol/klavye ile gezinme kipi: seçim imleci görünür, seçim fare gibi "üstüne gelir".</summary>
        public static bool Active => Instance != null && Instance.padMode;

        private readonly List<RaycastResult> hits = new List<RaycastResult>();
        private PointerEventData pointer;
        private bool padMode;
        private GameObject lastSelected;
        private GameObject lastReachable;
        private GameObject hoverTarget;
        private float recheckAt;
        private SelectionCursor cursor;
        private PlayerInputReader player;
        private bool playerSearched;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Instance != null || PlatformInfo.IsMobile)
                return;
            var go = new GameObject("GamepadNavigator");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GamepadNavigator>();
        }

        private void Awake()
        {
            cursor = SelectionCursor.Create(transform);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this)
                Instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            playerSearched = false;
            lastSelected = lastReachable = null;
            ClearHover();
        }

        private void Update()
        {
            var events = EventSystem.current;
            DetectMode();

            if (events == null)
            {
                cursor.Hide();
                return;
            }

            if (GameplayRunning())
            {
                if (events.currentSelectedGameObject != null)
                    events.SetSelectedGameObject(null);
                ClearHover();
                cursor.Hide();
                lastSelected = lastReachable = null;
                return;
            }

            if (!padMode)
            {
                ClearHover();
                cursor.Hide();
                return;
            }

            var selected = events.currentSelectedGameObject;
            if (selected != lastSelected)
            {
                // Gezinme perdenin altına kaçtıysa geri al.
                if (selected != null && lastReachable != null && IsUsable(lastReachable) && !IsReachable(selected))
                {
                    events.SetSelectedGameObject(lastReachable);
                    selected = lastReachable;
                }
                else if (selected != null && lastSelected != null)
                {
                    SfxPlayer.Play(SfxId.UiHover);
                }
                lastSelected = selected;
                recheckAt = 0f;
            }

            // Seçili öğe kayboldu, kapandı ya da bir pencerenin altında kaldı: yenisini seç.
            if (Time.unscaledTime >= recheckAt)
            {
                recheckAt = Time.unscaledTime + RecheckSeconds;
                if (selected == null || !IsUsable(selected) || !IsReachable(selected))
                {
                    selected = FindBest();
                    events.SetSelectedGameObject(selected);
                    lastSelected = selected;
                }
                if (selected != null)
                    lastReachable = selected;
            }

            if (selected != null && UiInput.SubmitPressed && selected.TryGetComponent(out Selectable submitted) &&
                submitted is Button)
                SfxPlayer.Play(UiSfx.ClickSound(submitted));

            Hover(selected);
            if (selected != null)
            {
                ScrollIntoView(selected);
                cursor.Show((RectTransform)selected.transform);
            }
            else
            {
                cursor.Hide();
            }
        }

        /// <summary>Kol/ok tuşu: kol kipi; fare kıpırdadı ya da tıkladı: fare kipi.</summary>
        private void DetectMode()
        {
            var pad = Gamepad.current;
            if (pad != null && (pad.leftStick.ReadValue().magnitude > StickThreshold || pad.dpad.ReadValue().sqrMagnitude > 0.25f ||
                                pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                                pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame))
                padMode = true;
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
                                     keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame))
                padMode = true;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue().magnitude > MouseWakeDistance ||
                                  mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                padMode = false;
        }

        /// <summary>Oyuncu sahnede ve oyun akıyor: menüde değiliz.</summary>
        private bool GameplayRunning()
        {
            if (!playerSearched)
            {
                player = FindAnyObjectByType<PlayerInputReader>();
                playerSearched = true;
            }
            return player != null && player.isActiveAndEnabled && Time.timeScale > 0f;
        }

        // ---- Seçim ----

        private static bool IsUsable(GameObject go)
        {
            if (go == null || !go.activeInHierarchy)
                return false;
            var selectable = go.GetComponent<Selectable>();
            return selectable != null && selectable.isActiveAndEnabled && selectable.IsInteractable() &&
                   selectable.navigation.mode != Navigation.Mode.None;
        }

        /// <summary>Öğenin ortasına ışın atınca ilk çıkan o mu (ya da onun bir parçası)? Perde altında kalmamış.</summary>
        private bool IsReachable(GameObject go)
        {
            var events = EventSystem.current;
            if (events == null || go == null)
                return false;
            var rect = go.transform as RectTransform;
            if (rect == null)
                return false;
            // Kaydırılan listede öğe görünmeyen kısımda olabilir: listenin kendisi erişilebilir mi, ona bakılır.
            var scroll = go.GetComponentInParent<ScrollRect>();
            var tree = go.GetComponentInParent<SkillTreeView>();
            if (scroll != null)
            {
                go = scroll.gameObject;
                rect = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            }
            else if (tree != null)
            {
                go = tree.gameObject;
                rect = (RectTransform)tree.transform;
            }
            pointer ??= new PointerEventData(events);
            pointer.position = ScreenCenter(rect);
            hits.Clear();
            events.RaycastAll(pointer, hits);
            if (hits.Count == 0)
                return false;
            var top = hits[0].gameObject;
            return top == go || top.transform.IsChildOf(go.transform);
        }

        /// <summary>Ekrandaki erişilebilir düğmelerin en üsttekisi (eşitse en soldaki).</summary>
        private GameObject FindBest()
        {
            GameObject best = null;
            var bestPosition = Vector2.zero;
            foreach (var selectable in Selectable.allSelectablesArray)
            {
                var go = selectable.gameObject;
                if (!IsUsable(go) || !IsReachable(go))
                    continue;
                var position = ScreenCenter((RectTransform)go.transform);
                if (best == null || position.y > bestPosition.y + 1f ||
                    (Mathf.Abs(position.y - bestPosition.y) <= 1f && position.x < bestPosition.x))
                {
                    best = go;
                    bestPosition = position;
                }
            }
            return best;
        }

        public static Vector2 ScreenCenter(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.rootCanvas.worldCamera
                : null;
            var center = rect.TransformPoint(rect.rect.center);
            return RectTransformUtility.WorldToScreenPoint(camera, center);
        }

        // ---- Fare gibi üstüne gelme ----

        private void Hover(GameObject target)
        {
            if (target == hoverTarget)
                return;
            ClearHover();
            if (target == null)
                return;
            hoverTarget = target;
            ExecuteEvents.ExecuteHierarchy(target, Pointer(target), ExecuteEvents.pointerEnterHandler);
        }

        private void ClearHover()
        {
            if (hoverTarget != null)
                ExecuteEvents.ExecuteHierarchy(hoverTarget, Pointer(hoverTarget), ExecuteEvents.pointerExitHandler);
            hoverTarget = null;
        }

        private PointerEventData Pointer(GameObject target)
        {
            var events = EventSystem.current;
            var data = new PointerEventData(events);
            if (target != null && target.transform is RectTransform rect)
                data.position = ScreenCenter(rect);
            data.pointerEnter = target;
            return data;
        }

        /// <summary>Kaydırılan bir listedeyse seçili öğe görünür kalacak kadar kaydırır.</summary>
        private static void ScrollIntoView(GameObject selected)
        {
            var tree = selected.GetComponentInParent<SkillTreeView>();
            if (tree != null)
            {
                tree.Reveal((RectTransform)selected.transform);
                return;
            }
            var scroll = selected.GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.content == null || !scroll.vertical)
                return;
            var viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            var item = (RectTransform)selected.transform;
            var corners = new Vector3[4];
            item.GetWorldCorners(corners);
            var top = viewport.InverseTransformPoint(corners[1]).y;
            var bottom = viewport.InverseTransformPoint(corners[0]).y;
            var view = viewport.rect;
            var shift = 0f;
            if (top > view.yMax)
                shift = top - view.yMax;
            else if (bottom < view.yMin)
                shift = bottom - view.yMin;
            if (Mathf.Abs(shift) < 0.5f)
                return;
            // İçerik yukarı kayarsa aşağıdaki öğeler görünür.
            var content = scroll.content;
            var local = viewport.TransformVector(new Vector3(0f, -shift - Mathf.Sign(shift) * 8f, 0f));
            content.position += local;
            scroll.velocity = Vector2.zero;
        }
    }
}
