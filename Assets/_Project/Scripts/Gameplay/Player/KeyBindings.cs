using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Klavye/fare tuş atamaları (ayarlardaki Tuşlar penceresi). Her eylemin bir birincil tuşu var; varsayılanı burada,
    /// oyuncunun seçtiği PlayerPrefs'te ("Shards.Key.&lt;kimlik&gt;"). Kol tuşları sabit.
    /// - PlayerInputReader eylemlerini kurarken birincil bağı buradan alır; atama değişince yeniden uygular.
    /// - Metinlerdeki [[kimlik]] yer tutucuları (Loc) o anki tuşun adıyla yazılır: "[[special]]: ..." → "Z: ...".
    /// - Bir tuş başka eyleme verilirse iki eylem tuşlarını değiş tokuş eder (iki eylem aynı tuşta kalmaz).
    /// - Eski yedek tuşlar (J saldırı, K kalkan, sayı tuş takımı) birincil olarak başka eyleme verildiyse susar.
    /// </summary>
    public static class KeyBindings
    {
        public const string PrefPrefix = "Shards.Key.";
        public const string NameKeyPrefix = "keys.action.";

        public readonly struct Entry
        {
            public readonly string Id;
            public readonly string DefaultPath;

            public Entry(string id, string defaultPath)
            {
                Id = id;
                DefaultPath = defaultPath;
            }

            /// <summary>Eylemin adı (dil dosyasında keys.action.&lt;kimlik&gt;).</summary>
            public string NameKey => NameKeyPrefix + Id;
        }

        /// <summary>Ayarlar penceresindeki sırayla bütün eylemler.</summary>
        public static readonly Entry[] All =
        {
            new Entry("up", "<Keyboard>/w"),
            new Entry("down", "<Keyboard>/s"),
            new Entry("left", "<Keyboard>/a"),
            new Entry("right", "<Keyboard>/d"),
            new Entry("attack", "<Mouse>/leftButton"),
            new Entry("block", "<Mouse>/rightButton"),
            new Entry("dodge", "<Keyboard>/space"),
            new Entry("interact", "<Keyboard>/e"),
            new Entry("special", "<Keyboard>/z"),
            new Entry("shield_special", "<Keyboard>/r"),
            new Entry("potion", "<Keyboard>/q"),
            new Entry("fire", "<Keyboard>/1"),
            new Entry("water", "<Keyboard>/2"),
            new Entry("lightning", "<Keyboard>/3"),
            new Entry("earth", "<Keyboard>/4"),
            new Entry("inventory", "<Keyboard>/i"),
            new Entry("map", "<Keyboard>/m"),
            new Entry("skills", "<Keyboard>/t"),
        };

        /// <summary>Büyücünün element eylemleri (MagicElement sırasıyla).</summary>
        public static readonly string[] ElementIds = { "fire", "water", "lightning", "earth" };

        /// <summary>Atama değişti (PlayerInputReader yeniden bağlar, HUD yazıları yenilenir).</summary>
        public static event Action Changed;

        private static readonly Dictionary<string, string> Paths = new Dictionary<string, string>();
        private static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            loaded = false;
            Changed = null;
            Loc.KeyName = TokenName;
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void InstallInEditor() => Loc.KeyName = TokenName;
#endif

        public static bool Has(string id) => IndexOf(id) >= 0;

        private static int IndexOf(string id)
        {
            for (var i = 0; i < All.Length; i++)
                if (All[i].Id == id)
                    return i;
            return -1;
        }

        public static string DefaultPath(string id)
        {
            var index = IndexOf(id);
            return index >= 0 ? All[index].DefaultPath : null;
        }

        /// <summary>Eylemin şu anki birincil tuşu (bağ yolu, ör. "&lt;Keyboard&gt;/z").</summary>
        public static string Path(string id)
        {
            EnsureLoaded();
            return Paths.TryGetValue(id, out var path) ? path : DefaultPath(id);
        }

        private static void EnsureLoaded()
        {
            if (loaded)
                return;
            loaded = true;
            Paths.Clear();
            foreach (var entry in All)
            {
                var saved = Application.isPlaying ? PlayerPrefs.GetString(PrefPrefix + entry.Id, string.Empty) : string.Empty;
                Paths[entry.Id] = string.IsNullOrEmpty(saved) ? entry.DefaultPath : saved;
            }
        }

        /// <summary>Tuşu verir; başka eylemde idiyse o eylem bunun eski tuşunu alır. Kaydeder.</summary>
        public static void Set(string id, string path)
        {
            if (!Has(id) || string.IsNullOrEmpty(path))
                return;
            EnsureLoaded();
            var old = Path(id);
            if (old == path)
                return;
            foreach (var entry in All)
            {
                if (entry.Id != id && Paths[entry.Id] == path)
                {
                    Paths[entry.Id] = old;
                    Save(entry.Id);
                }
            }
            Paths[id] = path;
            Save(id);
            Notify();
        }

        public static void ResetAll()
        {
            EnsureLoaded();
            foreach (var entry in All)
            {
                Paths[entry.Id] = entry.DefaultPath;
                PlayerPrefs.DeleteKey(PrefPrefix + entry.Id);
            }
            PlayerPrefs.Save();
            Notify();
        }

        private static void Save(string id)
        {
            if (Paths[id] == DefaultPath(id))
                PlayerPrefs.DeleteKey(PrefPrefix + id);
            else
                PlayerPrefs.SetString(PrefPrefix + id, Paths[id]);
            PlayerPrefs.Save();
        }

        private static void Notify()
        {
            Changed?.Invoke();
            Loc.NotifyChanged();
        }

        /// <summary>Bu tuş birincil olarak bir eyleme atanmış mı (yedek tuşlar susar)?</summary>
        public static bool IsAssigned(string path)
        {
            EnsureLoaded();
            foreach (var pair in Paths)
                if (string.Equals(pair.Value, path, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        /// <summary>
        /// Eylemin klavye/fare bağlarına atamayı uygular: primaryIndex birincil bağ; diğer klavye/fare bağları (yedekler)
        /// başka bir eylemin birincil tuşuysa susturulur.
        /// </summary>
        public static void Apply(InputAction action, string id, int primaryIndex = 0)
        {
            if (action == null)
                return;
            var path = Path(id);
            for (var i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (binding.isComposite)
                    continue;
                if (i == primaryIndex)
                {
                    if (binding.path == path)
                        action.RemoveBindingOverride(i);
                    else
                        action.ApplyBindingOverride(i, path);
                    continue;
                }
                if (!IsKeyboardOrMouse(binding.path) || binding.isPartOfComposite)
                    continue;
                if (IsAssigned(binding.path))
                    action.ApplyBindingOverride(i, string.Empty);
                else
                    action.RemoveBindingOverride(i);
            }
        }

        public static bool IsKeyboardOrMouse(string path) =>
            path != null && (path.StartsWith("<Keyboard>", StringComparison.OrdinalIgnoreCase) ||
                             path.StartsWith("<Mouse>", StringComparison.OrdinalIgnoreCase));

        /// <summary>Menü kısayolları (Envanter, Harita...) için: tuşa bu karede basıldı mı?</summary>
        public static bool WasPressed(string id)
        {
            var control = Control(Path(id));
            return control != null && control.wasPressedThisFrame;
        }

        /// <summary>Tuş yolunun cihaz adı atılmış hali ("&lt;Keyboard&gt;/tab" → "tab"); her kare kesilip çöp üretmesin.</summary>
        private static readonly Dictionary<string, string> controlNames = new Dictionary<string, string>();

        private static string ControlName(string path, string prefix)
        {
            if (!controlNames.TryGetValue(path, out var name))
            {
                name = path.Substring(prefix.Length);
                controlNames[path] = name;
            }
            return name;
        }

        private static ButtonControl Control(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;
            if (path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase))
                return Keyboard.current?.TryGetChildControl<ButtonControl>(ControlName(path, "<Keyboard>/"));
            if (path.StartsWith("<Mouse>/", StringComparison.OrdinalIgnoreCase))
                return Mouse.current?.TryGetChildControl<ButtonControl>(ControlName(path, "<Mouse>/"));
            return null;
        }

        /// <summary>
        /// Tuşun ekranda yazan adı: fare tuşları ve boşluk dil dosyasından (keys.name.*), harfler klavyenin kendi
        /// düzeninde (Türkçe Q klavyede de doğru harf).
        /// </summary>
        public static string DisplayName(string path)
        {
            if (string.IsNullOrEmpty(path))
                return "-";
            var control = path.Substring(path.IndexOf('/') + 1);
            var named = Loc.GetOr("keys.name." + control.ToLowerInvariant(), null);
            if (!string.IsNullOrEmpty(named))
                return named;
            if (path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase) && Keyboard.current != null)
            {
                var key = Keyboard.current.TryGetChildControl<KeyControl>(control);
                if (key != null && !string.IsNullOrEmpty(key.displayName))
                    return key.displayName.ToUpperInvariant();
            }
            return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice)
                .ToUpperInvariant();
        }

        /// <summary>Loc yer tutucusu: [[special]] → "Z"; [[attack.short]] gibi kısa ad (dar HUD kutuları) varsa o.</summary>
        private static bool OnTouch
        {
            get
            {
                try
                {
                    return Core.PlatformInfo.IsMobile;
                }
                catch (UnityEngine.UnityException)
                {
                    return false;
                }
            }
        }

        private static string TokenName(string token)
        {
            var shortForm = token.EndsWith(".short", StringComparison.Ordinal);
            var id = shortForm ? token.Substring(0, token.Length - ".short".Length) : token;
            if (!Has(id))
                return null;
            // Telefonda klavye tuşu yok (SHA-221): yetenekler kendiliğinden, takla ve iksir kendi tuşunda.
            if (OnTouch)
            {
                var touch = Loc.GetOr("keys.touch." + id, null);
                if (!string.IsNullOrEmpty(touch))
                    return touch;
            }
            var path = Path(id);
            if (shortForm)
            {
                var control = path.Substring(path.IndexOf('/') + 1).ToLowerInvariant();
                var named = Loc.GetOr("keys.short." + control, null);
                if (!string.IsNullOrEmpty(named))
                    return named;
            }
            return DisplayName(path);
        }
    }
}
