using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ShardsOfTheRealm.Core.Localization
{
    /// <summary>
    /// Oyundaki bütün yazılar: StreamingAssets/Languages/&lt;dil&gt;.txt dosyalarından okunur (build'de
    /// ShardsOfTheRealm_Data/StreamingAssets/Languages; Not Defteri ile düzenlenir, oyun yeniden açılınca gelir).
    /// Satır biçimi "anahtar = metin"; # ile başlayan satır yorumdur; metinde \n yeni satır, {0} {1} yer tutucudur.
    /// Seçili dilde olmayan anahtar Türkçeden (tr.txt) gelir, orada da yoksa "#anahtar" görünür.
    /// Dil seçimi PlayerPrefs'te saklanır (LanguagePrefKey); ilk açılışta Türkçe.
    /// </summary>
    public static class Loc
    {
        public const string DefaultLanguage = "tr";
        public const string FolderName = "Languages";
        /// <summary>Android'de klasör listelenemez: dil kodları bu dosyada (build öncesi yazılır).</summary>
        public const string IndexFileName = "languages.txt";
        /// <summary>Her dil dosyasında dilin kendi adı (ör. "Türkçe", "English").</summary>
        public const string LanguageNameKey = "language.name";
        public const string LanguagePrefKey = "Shards.Language";
        /// <summary>Büyük/küçük harf için dilin kültürü (ör. "tr-TR": i/İ doğru çevrilir); yoksa değişmez kültür.</summary>
        public const string CultureKey = "language.culture";

        private static Dictionary<string, string> current;
        private static Dictionary<string, string> fallback;
        private static string language;
        private static CultureInfo culture;

        /// <summary>Dil değişti ya da dosyalar yeniden okundu (sahnedeki LocalizedText'ler yenilenir).</summary>
        public static event Action Changed;

        /// <summary>
        /// Metindeki tuş yer tutucusu: [[special]] gibi, o eylemin o anki tuşunun adıyla değişir (tuş atama). Ad
        /// verici oyun tarafında kurulur (KeyBindings); kurulu değilse yer tutucu kimliği büyük harfle yazılır.
        /// </summary>
        public const string KeyTokenOpen = "[[";
        public const string KeyTokenClose = "]]";

        public static Func<string, string> KeyName { get; set; }

        /// <summary>Metinler değişmeden yeniden yazılsın (ör. tuş atandı): LocalizedText'ler yenilenir.</summary>
        public static void NotifyChanged() => Changed?.Invoke();

        /// <summary>[[kimlik]] yer tutucularını tuş adlarıyla doldurur.</summary>
        public static string ResolveKeys(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(KeyTokenOpen, StringComparison.Ordinal) < 0)
                return text;
            var builder = new StringBuilder(text.Length);
            var index = 0;
            while (index < text.Length)
            {
                var open = text.IndexOf(KeyTokenOpen, index, StringComparison.Ordinal);
                if (open < 0)
                    break;
                var close = text.IndexOf(KeyTokenClose, open + KeyTokenOpen.Length, StringComparison.Ordinal);
                if (close < 0)
                    break;
                var id = text.Substring(open + KeyTokenOpen.Length, close - open - KeyTokenOpen.Length);
                if (!IsTokenId(id))
                {
                    // "[[[e]]]" gibi: ilk köşeli parantez metnin kendisi.
                    builder.Append(text, index, open + 1 - index);
                    index = open + 1;
                    continue;
                }
                builder.Append(text, index, open - index);
                var name = KeyName?.Invoke(id);
                builder.Append(string.IsNullOrEmpty(name) ? id.ToUpperInvariant() : name);
                index = close + KeyTokenClose.Length;
            }
            builder.Append(text, index, text.Length - index);
            return builder.ToString();
        }

        private static bool IsTokenId(string id)
        {
            if (id.Length == 0)
                return false;
            foreach (var c in id)
                if (!(char.IsLetterOrDigit(c) || c == '_' || c == '.'))
                    return false;
            return true;
        }

        /// <summary>Boş değilse dosyalar bu klasörden okunur (testler için).</summary>
        public static string FolderOverride { get; set; }

        public static string Folder =>
            string.IsNullOrEmpty(FolderOverride) ? Path.Combine(Application.streamingAssetsPath, FolderName) : FolderOverride;

        public static string FilePath(string code) => Path.Combine(Folder, code + ".txt");

        /// <summary>Seçili dilin kodu (ör. "tr", "en").</summary>
        public static string Language
        {
            get
            {
                EnsureLoaded();
                return language;
            }
        }

        /// <summary>Seçili dilin kültürü (büyük/küçük harf dönüşümü için).</summary>
        public static CultureInfo Culture
        {
            get
            {
                EnsureLoaded();
                if (culture != null)
                    return culture;
                culture = CultureInfo.InvariantCulture;
                if (current.TryGetValue(CultureKey, out var name) && !string.IsNullOrEmpty(name))
                {
                    try
                    {
                        culture = new CultureInfo(name);
                    }
                    catch (CultureNotFoundException)
                    {
                    }
                }
                return culture;
            }
        }

        /// <summary>İlk harfi seçili dilin kurallarıyla büyütür.</summary>
        public static string Capitalize(string text) =>
            string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0], Culture) + text.Substring(1);

        /// <summary>
        /// Telefon metni: telefonda "anahtar.touch" varsa "anahtar" yerine o gelir (klavye / fare yazıları yerine dokunma;
        /// ör. "Esc: Atla" yerine "Geçmek için dokun"). Yalnız dil dosyasına satır eklemek yeter.
        /// </summary>
        public const string TouchSuffix = ".touch";

        private static bool OnTouch
        {
            get
            {
                try
                {
                    return PlatformInfo.IsMobile;
                }
                catch (UnityException)
                {
                    // Editörde EditorPrefs her yerden okunamaz (ör. serileştirme sırasında): bilgisayar metni.
                    return false;
                }
            }
        }

        /// <summary>Anahtarın metni (seçili dil, yoksa Türkçe, o da yoksa "#anahtar"); telefonda varsa ".touch" sürümü.</summary>
        public static string Get(string key)
        {
            EnsureLoaded();
            if (key != null && OnTouch && !key.EndsWith(TouchSuffix, StringComparison.Ordinal))
            {
                var touchKey = key + TouchSuffix;
                if (current.TryGetValue(touchKey, out var touch) || fallback.TryGetValue(touchKey, out touch))
                    return ResolveKeys(touch);
            }
            if (key != null && current.TryGetValue(key, out var value))
                return ResolveKeys(value);
            if (key != null && fallback.TryGetValue(key, out value))
                return ResolveKeys(value);
            return "#" + key;
        }

        /// <summary>Anahtar yoksa fallbackText (ör. veri dosyasındaki eski metin).</summary>
        public static string GetOr(string key, string fallbackText)
        {
            EnsureLoaded();
            if (key != null && current.TryGetValue(key, out var value))
                return ResolveKeys(value);
            if (key != null && fallback.TryGetValue(key, out value))
                return ResolveKeys(value);
            return fallbackText;
        }

        /// <summary>
        /// Anahtarı olduğu gibi döndürür: metin sonra Get ile alınacaksa (ör. tabloda saklanan anahtarlar) anahtarın
        /// tr.txt'de olduğunu testler bu işaretten bilir.
        /// </summary>
        public static string Key(string key) => key;

        /// <summary>Metindeki {0}, {1}... yer tutucularını doldurur (sayılar noktalı ondalıkla).</summary>
        public static string Format(string key, params object[] args) => Fill(Get(key), args);

        // METİNLERDEKİ SAYILAR İÇİN STANDART (dil dosyalarının başında da yazar):
        //  - Oyundaki bir değerden gelen sayı metne elle yazılmaz: metinde {0}, {1}... olur, kod doldurur.
        //  - Kod yalnızca çıplak sayıyı verir (Number / Percent): işaret (+/-), yüzde (%) ve birim metindedir.
        //    Türkçe "%{0}", İngilizce "{0}%" — yüzdenin yeri dile göredir, kodda "%" eklenmez.
        //  - Yalnızca yüzde gösterilecekse (metin yoksa) PercentText: dilin "common.percent" kalıbını kullanır.

        /// <summary>
        /// Metne konacak sayı: tamsa tam, değilse en çok 2 ondalık (noktalı). İşareti metin taşıyorsa büyüklüğü ver
        /// (Mathf.Abs); işaret değiştirmez, verilen değer neyse odur.
        /// </summary>
        public static string Number(float value)
        {
            var rounded = Mathf.Round(value);
            return Mathf.Abs(value - rounded) < 0.005f
                ? ((int)rounded).ToString(CultureInfo.InvariantCulture)
                : value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>Oranın yüzdesi, "%" olmadan (0.15 -> "15", 0.125 -> "12.5").</summary>
        public static string Percent(float fraction) => Number(Mathf.Round(fraction * 1000f) / 10f);

        /// <summary>Tek başına yüzde yazısı, dilin kalıbıyla (Türkçe "%15", İngilizce "15%").</summary>
        public static string PercentText(float fraction) => Format("common.percent", Percent(fraction));

        public static string Fill(string text, params object[] args)
        {
            if (args == null || args.Length == 0 || string.IsNullOrEmpty(text))
                return text;
            try
            {
                return string.Format(CultureInfo.InvariantCulture, text, args);
            }
            catch (FormatException)
            {
                return text;
            }
        }

        public static bool Has(string key)
        {
            EnsureLoaded();
            return key != null && (current.ContainsKey(key) || fallback.ContainsKey(key));
        }

        /// <summary>Dili değiştirir ve kaydeder; dosya yoksa bir şey yapmaz.</summary>
        public static bool SetLanguage(string code)
        {
            if (string.IsNullOrEmpty(code) || ReadFile(code) == null)
                return false;
            PlayerPrefs.SetString(LanguagePrefKey, code);
            PlayerPrefs.Save();
            Load(code);
            return true;
        }

        /// <summary>Dosyaları yeniden okur (ör. editörde tr.txt düzenlenince).</summary>
        public static void Reload()
        {
            current = null;
            EnsureLoaded();
        }

        /// <summary>Kullanılabilen diller: (kod, dilin kendi adı), Türkçe başta.</summary>
        public static List<(string code, string name)> Available()
        {
            var codes = new List<string>();
            try
            {
                if (Directory.Exists(Folder))
                {
                    foreach (var file in Directory.GetFiles(Folder, "*.txt"))
                    {
                        var name = Path.GetFileNameWithoutExtension(file);
                        if (Path.GetFileName(file) != IndexFileName)
                            codes.Add(name);
                    }
                }
                else if (ReadText(Path.Combine(Folder, IndexFileName)) is { } index)
                {
                    foreach (var line in index.Split('\n'))
                    {
                        var code = line.Trim();
                        if (code.Length > 0)
                            codes.Add(code);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Diller listelenemedi: " + e.Message);
            }
            if (!codes.Contains(DefaultLanguage))
                codes.Add(DefaultLanguage);
            codes.Sort((a, b) => a == DefaultLanguage ? -1 : b == DefaultLanguage ? 1 : string.CompareOrdinal(a, b));
            var result = new List<(string, string)>();
            foreach (var code in codes)
            {
                var table = code == language && current != null ? current : ReadFile(code);
                result.Add((code, table != null && table.TryGetValue(LanguageNameKey, out var name) ? name : code));
            }
            return result;
        }

        /// <summary>"anahtar = metin" satırlarını okur; # yorum, boş satır atlanır; \n yeni satır, \\ ters bölü.</summary>
        public static Dictionary<string, string> Parse(string text)
        {
            var table = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(text))
                return table;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                var trimmed = line.TrimStart();
                if (trimmed.Length == 0 || trimmed[0] == '#')
                    continue;
                var equals = line.IndexOf('=');
                if (equals <= 0)
                    continue;
                var key = line.Substring(0, equals).Trim();
                if (key.Length == 0)
                    continue;
                table[key] = Unescape(line.Substring(equals + 1).Trim());
            }
            return table;
        }

        public static string Unescape(string value)
        {
            if (value.IndexOf('\\') < 0)
                return value;
            var builder = new StringBuilder(value.Length);
            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                if (c == '\\' && i + 1 < value.Length)
                {
                    var next = value[++i];
                    builder.Append(next == 'n' ? '\n' : next == 't' ? '\t' : next);
                }
                else
                {
                    builder.Append(c);
                }
            }
            return builder.ToString();
        }

        /// <summary>Metni dosyaya yazılacak hâle getirir (yeni satır \n olur).</summary>
        public static string Escape(string value) =>
            (value ?? string.Empty).Replace("\\", "\\\\").Replace("\r", string.Empty).Replace("\n", "\\n");

        private static void EnsureLoaded()
        {
            if (current != null)
                return;
            var saved = PlayerPrefs.GetString(LanguagePrefKey, DefaultLanguage);
            Load(string.IsNullOrEmpty(saved) ? DefaultLanguage : saved);
        }

        private static void Load(string code)
        {
            fallback = ReadFile(DefaultLanguage) ?? new Dictionary<string, string>();
            if (fallback.Count == 0)
                Debug.LogWarning("Türkçe metin dosyası bulunamadı: " + FilePath(DefaultLanguage));
            var table = code == DefaultLanguage ? fallback : ReadFile(code);
            if (table == null)
            {
                code = DefaultLanguage;
                table = fallback;
            }
            language = code;
            current = table;
            culture = null;
            Changed?.Invoke();
        }

        private static Dictionary<string, string> ReadFile(string code)
        {
            var text = ReadText(FilePath(code));
            return text == null ? null : Parse(text);
        }

        /// <summary>Dosyayı okur; Android'de StreamingAssets APK içinde olduğu için web isteğiyle. Yoksa null.</summary>
        private static string ReadText(string path)
        {
            try
            {
                if (path.Contains("://"))
                {
                    using var request = UnityWebRequest.Get(path);
                    var operation = request.SendWebRequest();
                    while (!operation.isDone)
                    {
                    }
                    return request.result == UnityWebRequest.Result.Success ? request.downloadHandler.text : null;
                }
                return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Metin dosyası okunamadı ({path}): {e.Message}");
                return null;
            }
        }
    }
}
