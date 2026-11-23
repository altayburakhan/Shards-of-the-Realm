using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Tuşlar penceresi (ayarlardan açılır; ana menüde ve oyun menüsünde aynı): iki sütunda bütün eylemler ve tuşları.
    /// Tuşa tıklayınca "Bir tuşa bas..." yanıp söner; basılan klavye tuşu ya da fare düğmesi atanır (KeyBindings),
    /// başka eylemde olan tuş seçilirse ikisi yer değiştirir. Esc dinlerken vazgeçer, değilse pencereyi kapatır.
    /// Kendi tuvalinde (1280x720) her şeyin üstünde açılır; kapanınca yok edilir. Açıkken ve kapandığı karede
    /// arkadaki menüler Esc / B okumaz (BlocksBack).
    /// </summary>
    public class KeyBindingsWindow : MonoBehaviour
    {
        public const int SortingOrder = 31000;
        private static readonly Vector2 WindowSize = new Vector2(1000f, 650f);
        private const float RowTop = -196f;
        private const float RowStep = 40f;
        private const float ColumnX = 232f;
        private const int RowsPerColumn = 9;
        private static readonly Color Cream = new Color(0.92f, 0.88f, 0.8f);
        private static readonly Color Muted = new Color(0.62f, 0.58f, 0.68f);
        private static readonly Color Gold = new Color(1f, 0.85f, 0.45f);

        private static KeyBindingsWindow open;
        private static int closedFrame = -1;

        private readonly Dictionary<string, Text> keyLabels = new Dictionary<string, Text>();
        private string listening;
        private bool waitRelease;
        private Font font;

        public static bool IsOpen => open != null;

        /// <summary>Pencere açık ya da bu karede kapandı: aynı Esc / B arkadaki ekranı da kapatmasın.</summary>
        public static bool BlocksBack => open != null || Time.frameCount == closedFrame;

        public static KeyBindingsWindow Open()
        {
            if (open != null)
                return open;
            var go = new GameObject("KeyBindingsWindow", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            open = go.AddComponent<KeyBindingsWindow>();
            open.Build();
            return open;
        }

        public void Close()
        {
            closedFrame = Time.frameCount;
            if (open == this)
                open = null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (open == this)
                open = null;
        }

        private void Build()
        {
            font = UiFonts.Body;
            var root = (RectTransform)transform;
            HudFactory.Fill(root, "Dim", new Color(0f, 0f, 0f, 0.7f)).raycastTarget = true;
            var window = HudFactory.Rect(root, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, WindowSize);
            var panel = Resources.Load<Sprite>(CampScreen.SmithyResources + "smithy_panel");
            // Çerçevenin içi saydam: arkadaki menü görünmesin diye koyu zemin.
            HudFactory.Fill(window, "Back", new Color(0.07f, 0.05f, 0.09f, 1f), 18f);
            if (panel != null)
                HudFactory.Sliced(window, "Frame", panel, false, 1f);
            else
                HudFactory.Frame(window);

            var title = HudFactory.Label(window, "Title", UiFonts.Title, 32, TextAnchor.MiddleCenter, Color.white);
            title.text = Loc.Get("keys.title");
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(400f, 40f));
            PixelTextEffect.ApplyGold(title).OutlineColor = new Color(0.12f, 0.05f, 0.02f, 1f);

            var hint = HudFactory.Label(window, "Hint", font, 16, TextAnchor.MiddleCenter, Muted);
            hint.text = Loc.Get("keys.hint");
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(WindowSize.x - 140f, 48f));

            Section(window, "keys.section.move", -ColumnX);
            Section(window, "keys.section.mage", ColumnX);
            for (var i = 0; i < KeyBindings.All.Length; i++)
            {
                var column = i < RowsPerColumn ? -1f : 1f;
                var row = i % RowsPerColumn;
                Row(window, KeyBindings.All[i], new Vector2(column * ColumnX, RowTop - row * RowStep));
            }

            var reset = MenuWidgets.FramedButton(window, "Reset", Loc.Get("keys.reset"), font, 16, null, null, 2f,
                new Vector2(0.5f, 0f), new Vector2(-130f, 30f), new Vector2(240f, 44f), false);
            reset.onClick.AddListener(() =>
            {
                listening = null;
                KeyBindings.ResetAll();
                SfxPlayer.Play(SfxId.UiConfirm);
                RefreshAll();
            });
            var back = MenuWidgets.FramedButton(window, UiSfx.BackButtonName, Loc.Get("common.back"), font, 16, null, null, 2f,
                new Vector2(0.5f, 0f), new Vector2(130f, 30f), new Vector2(240f, 44f), false);
            back.onClick.AddListener(Close);
            RefreshAll();
        }

        private void Section(RectTransform window, string key, float x)
        {
            var label = HudFactory.Label(window, "Section", font, 16, TextAnchor.MiddleCenter, Gold);
            label.text = Loc.Get(key);
            Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, -150f), new Vector2(420f, 24f));
            var rule = HudFactory.Fill(window, "Rule", new Color(Gold.r, Gold.g, Gold.b, 0.35f));
            Place(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, -176f), new Vector2(420f, 2f));
        }

        private void Row(RectTransform window, KeyBindings.Entry entry, Vector2 position)
        {
            var row = HudFactory.Rect(window, entry.Id, new Vector2(0.5f, 1f), position, new Vector2(420f, 34f));
            var name = HudFactory.Label(row, "Name", font, 16, TextAnchor.MiddleLeft, Cream);
            name.text = Loc.Get(entry.NameKey);
            Place(name.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(286f, 24f));
            var button = MenuWidgets.FramedButton(row, "Key", string.Empty, font, 16, null, null, 2f, new Vector2(1f, 0.5f),
                Vector2.zero, new Vector2(124f, 34f), false);
            var label = button.GetComponentInChildren<Text>(true);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            keyLabels[entry.Id] = label;
            var id = entry.Id;
            button.onClick.AddListener(() =>
            {
                listening = id;
                // Düğmeye basan fare tuşu bırakılmadan dinlemeye başlama (yoksa sol tık hemen atanırdı).
                waitRelease = true;
                RefreshAll();
            });
        }

        private void RefreshAll()
        {
            foreach (var pair in keyLabels)
            {
                pair.Value.text = pair.Key == listening ? Loc.Get("keys.press") : KeyBindings.DisplayName(KeyBindings.Path(pair.Key));
                pair.Value.color = pair.Key == listening ? Gold : MenuWidgets.ButtonText;
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (listening == null)
            {
                if (UiInput.BackPressed)
                    Close();
                return;
            }

            // Dinlerken "Bir tuşa bas..." yanıp söner.
            if (keyLabels.TryGetValue(listening, out var blinking))
                blinking.color = Color.Lerp(Gold, Cream, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                listening = null;
                closedFrame = Time.frameCount; // aynı Esc arkadaki menüyü de kapatmasın
                RefreshAll();
                return;
            }
            if (waitRelease)
            {
                // Başlatan tık / Enter / kolun A'sı bırakılana kadar bekle (yoksa o tuş hemen atanırdı).
                var held = (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed)) ||
                           (keyboard != null && keyboard.anyKey.isPressed);
                if (!held)
                    waitRelease = false;
                return;
            }

            var path = PressedPath(keyboard, mouse);
            if (path == null)
                return;
            KeyBindings.Set(listening, path);
            SfxPlayer.Play(SfxId.UiConfirm);
            listening = null;
            RefreshAll();
        }

        /// <summary>Bu karede basılan klavye tuşu ya da fare düğmesinin bağ yolu (Esc hariç).</summary>
        private static string PressedPath(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard != null)
            {
                foreach (var key in keyboard.allKeys)
                {
                    if (key == null || key.keyCode == Key.Escape || !key.wasPressedThisFrame)
                        continue;
                    return "<Keyboard>/" + key.name;
                }
            }
            if (mouse != null)
            {
                foreach (var button in new ButtonControl[]
                         { mouse.leftButton, mouse.rightButton, mouse.middleButton, mouse.forwardButton, mouse.backButton })
                {
                    if (button != null && button.wasPressedThisFrame)
                        return "<Mouse>/" + button.name;
                }
            }
            return null;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
