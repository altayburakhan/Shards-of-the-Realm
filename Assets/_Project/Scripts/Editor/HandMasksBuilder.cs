using System.Collections.Generic;
using System.IO;
using ShardsOfTheRealm.Gameplay.Animation;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Gövde karelerindeki silah elini (yumruğu) bulur ve Resources/HandMasks'e yazar. Soketin (tutma noktası) en yakın ten
    /// pikselinden başlayıp çevredeki ten piksellerini toplar; kol da tenli olduğu için yumruğun ortasına göre Radius
    /// içinde kalınır. Ten piksellerine değen koyu çizgi de yumruğa katılır (el kılıcın üstünde çizgisiyle görünsün).
    /// Kareler PNG'den okunur, içe aktarma ayarı (Read/Write) gerekmez. Yalnızca gövde kareleri değişince yeniden kurulur:
    /// yeniden kurulum kılıcı yumruğun ortasına geri oturtur (sonradan yapılan küçük ince ayarlar ortaya karışır).
    /// </summary>
    public static class HandMasksBuilder
    {
        public const string AssetPath = "Assets/_Project/Resources/HandMasks.asset";
        /// <summary>Yumruğun ortasından en uzak piksel (piksel).</summary>
        public const float Radius = 3.5f;
        /// <summary>Soketten en yakın ten pikseline en çok bu kadar (piksel) bakılır.</summary>
        public const int SeedSearch = 2;

        /// <summary>Gövdenin ten tonları (açıktan koyuya) ve çizgi rengi.</summary>
        public static readonly Color32[] Skin =
        {
            new Color32(0xFB, 0xE0, 0xC8, 255), new Color32(0xF2, 0xB9, 0x94, 255), new Color32(0xD9, 0x8B, 0x6C, 255),
            new Color32(0xC9, 0x73, 0x4F, 255), new Color32(0xA8, 0x5A, 0x4A, 255),
        };
        public static readonly Color32 Outline = new Color32(0x1A, 0x12, 0x20, 255);

        [MenuItem("Tools/Shards/Rebuild Hand Masks")]
        public static void BuildMenu() => Build();

        /// <summary>
        /// Maskeleri kurar; her animasyon (kare adının son numarası dışındaki kısmı, ör. body_run_east_) birlikte ele alınır:
        /// - Her karede yumruk kabza çizgisinde ve karenin soketinin çevresinde aranır: kılıç karenin gerçek yumruğunu izler
        ///   (soketler kareler arasında yumruktan fazla oynayabilir).
        /// - Yumruğu bulunamayan kare, öteki karelerin düzeltmelerinin ortancasının gösterdiği yerde yeniden aranır.
        /// - Yine bulunamayan kare pikselsiz kalır ve ortak düzeltmeyi alır: kılıç kareler arasında sıçramaz.
        /// - Kılıcın önde olduğu karelerden birinde bile yumruk yoksa animasyon "steady" değildir: yumruk kendiliğinden
        ///   öne çizilmez (el bir anda belirip kaybolmaz); ince ayardaki "El kabzanın üstünde" yine de çizdirir.
        /// Daha önce maskesi olan karede yumruk aynı noktada aranır (keepGrips): sonradan yapılan ince ayarlar yeniden
        /// kurulumda yumruğun ortasına geri çekilmez. Yeni karede soket + o anki ince ayar kullanılır.
        /// save false ise asset'e yazılmaz, bellekte yeni bir kopya döner (testler).
        /// </summary>
        public static HandMasks Build(bool save = true, bool keepGrips = true)
        {
            var sockets = CharacterSocketsBuilder.GetOrCreate();
            // Kılıç ince ayarla kaydırıldıysa yumruk kılıcın oturduğu yerde aranır.
            var tuning = EquipmentTuningEditor.GetOrCreateAsset();
            var asset = AssetDatabase.LoadAssetAtPath<HandMasks>(AssetPath);

            var groups = new Dictionary<string, List<SocketFrame>>();
            var order = new List<string>();
            foreach (var frame in sockets.Frames)
            {
                if (frame.body == null)
                    continue;
                var key = AnimationOf(frame.body.name);
                if (!groups.TryGetValue(key, out var group))
                {
                    groups[key] = group = new List<SocketFrame>();
                    order.Add(key);
                }
                group.Add(frame);
            }

            var list = new List<HandMask>();
            foreach (var key in order)
                list.AddRange(BuildAnimation(groups[key], tuning, keepGrips ? asset : null));

            if (!save)
            {
                var copy = ScriptableObject.CreateInstance<HandMasks>();
                copy.hideFlags = HideFlags.DontSave;
                copy.Set(list);
                return copy;
            }
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<HandMasks>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
            asset.Set(list);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        /// <summary>Kare adının animasyonu: son "_numara" atılır (body_run_east_2 -> body_run_east).</summary>
        public static string AnimationOf(string spriteName)
        {
            var cut = spriteName.LastIndexOf('_');
            return cut > 0 ? spriteName.Substring(0, cut) : spriteName;
        }

        private static List<HandMask> BuildAnimation(List<SocketFrame> frames, EquipmentAdjustments tuning, HandMasks previous)
        {
            var count = frames.Count;
            var grips = new Vector2[count];
            var angles = new float[count];
            var flips = new bool[count];
            var fronts = new bool[count];
            var textures = new Texture2D[count];
            var found = new HandMask?[count];
            for (var i = 0; i < count; i++)
            {
                var frame = frames[i];
                var tweak = tuning != null ? tuning.Resolve(frame.direction, frame.pose) : EquipmentAdjustments.Adjustment.None;
                grips[i] = previous != null && previous.TryGet(frame.body, out var old)
                    ? old.grip
                    : HandMask.GripOf(frame.weapon, tweak.weaponOffset);
                angles[i] = frame.weaponAngle + tweak.weaponAngle;
                flips[i] = frame.bodyFlip;
                var layer = tweak.weaponLayer;
                fronts[i] = frame.weaponVisible && (layer == EquipmentAdjustments.Layer.Unchanged
                    ? frame.weaponFront
                    : layer == EquipmentAdjustments.Layer.Front);
                textures[i] = new Texture2D(2, 2);
                textures[i].LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(frame.body)));
                if (TryFindAlongHilt(textures[i], grips[i], angles[i], flips[i], frame.weapon, out var mask))
                    found[i] = mask;
            }

            var result = new List<HandMask>();
            var corrections = new List<Vector2>();
            for (var i = 0; i < count; i++)
            {
                if (found[i].HasValue)
                    corrections.Add(found[i].Value.center - grips[i]);
            }
            if (corrections.Count > 0)
            {
                var common = Median(corrections);
                for (var i = 0; i < count; i++)
                {
                    // Bulunamayan karede ortak düzeltmenin gösterdiği yerde yeniden ara.
                    if (!found[i].HasValue && TryFind(textures[i], grips[i] + common, flips[i], out var retry))
                        found[i] = retry;
                }

                var steady = true;
                for (var i = 0; i < count; i++)
                    steady &= !fronts[i] || found[i].HasValue;

                for (var i = 0; i < count; i++)
                {
                    var mask = found[i] ?? new HandMask { center = grips[i] + common, pixels = new Vector2Int[0] };
                    mask.body = frames[i].body;
                    mask.grip = grips[i];
                    mask.steady = steady;
                    result.Add(mask);
                }
            }

            foreach (var texture in textures)
                Object.DestroyImmediate(texture);
            return result;
        }

        /// <summary>Kabza çizgisinde (tutma noktasından namluya doğru) aranacak en uzak ve en geri noktalar (piksel).</summary>
        public const float HiltAhead = 8f;
        public const float HiltBehind = 3f;

        /// <summary>
        /// Kılıcın içinden geçtiği yumruk: kabza çizgisi boyunca (tutma noktasının biraz gerisinden namluya doğru) ten
        /// aranır; bulunan yumruklardan ortası tutma noktasına en yakın olanı seçilir. Tutma noktası ince ayarla elin
        /// dışına (ör. kabzanın ucu yumruğun altında kalsın diye aşağıya) kaydırılmış olsa da kılıcı tutan el bulunur.
        /// grip ve açı soket düzleminde (açı: 0 sağ, 90 yukarı).
        /// </summary>
        public static bool TryFindAlongHilt(Texture2D texture, Vector2 grip, float angleDegrees, bool flip, out HandMask best) =>
            TryFindAlongHilt(texture, grip, angleDegrees, flip, grip, out best);

        /// <summary>
        /// Kabza çizgisi boyunca ve karenin kendi soketinin (çizimdeki tutma noktası) çevresinde arar. Soket karenin elini
        /// gösterir; ince ayar kayması animasyonun bütününe göre yapıldığından tek tek karelerde elden kopabilir.
        /// </summary>
        public static bool TryFindAlongHilt(Texture2D texture, Vector2 grip, float angleDegrees, bool flip, Vector2 socket,
            out HandMask best)
        {
            best = default;
            var found = false;
            var bestDistance = float.MaxValue;
            // Soket düzleminde y aşağıdır: yukarı bakan açı -y yönündedir.
            var direction = new Vector2(Mathf.Cos(angleDegrees * Mathf.Deg2Rad), -Mathf.Sin(angleDegrees * Mathf.Deg2Rad));
            for (var t = -HiltBehind; t <= HiltAhead + 1f; t += 1f)
            {
                // Son tur: soketin kendisi.
                var point = t > HiltAhead ? socket : grip + direction * t;
                if (!TryFind(texture, point, flip, out var mask))
                    continue;
                var distance = Vector2.Distance(mask.center, grip);
                if (distance < bestDistance - 0.01f)
                {
                    bestDistance = distance;
                    best = mask;
                    found = true;
                }
            }
            return found;
        }

        /// <summary>Bileşen bileşen ortanca.</summary>
        public static Vector2 Median(List<Vector2> values)
        {
            var xs = new List<float>();
            var ys = new List<float>();
            foreach (var v in values)
            {
                xs.Add(v.x);
                ys.Add(v.y);
            }
            xs.Sort();
            ys.Sort();
            float Mid(List<float> sorted) =>
                sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2f;
            return new Vector2(Mid(xs), Mid(ys));
        }

        public static bool IsSkin(Color32 c)
        {
            if (c.a < 128)
                return false;
            foreach (var s in Skin)
            {
                if (s.r == c.r && s.g == c.g && s.b == c.b)
                    return true;
            }
            return false;
        }

        public static bool IsOutline(Color32 c) => c.a >= 128 && c.r == Outline.r && c.g == Outline.g && c.b == Outline.b;

        /// <summary>
        /// Karedeki yumruk. socket: soket düzleminde (sol üstten, y aşağı; flip'te aynalanmış görüntüde) tutma noktası.
        /// Bulunan pikseller dokunun kendi düzlemindedir (sol alttan, aynalanmamış).
        /// </summary>
        public static bool TryFind(Texture2D texture, Vector2 socket, bool flip, out HandMask mask)
        {
            mask = default;
            var width = texture.width;
            var height = texture.height;
            var pixels = texture.GetPixels32();
            Color32 At(int x, int y) => x < 0 || y < 0 || x >= width || y >= height ? default : pixels[y * width + x];

            // Soket dokunun düzlemine: x aynalanır, y alttan sayılır.
            var sx = flip ? width - 1 - socket.x : socket.x;
            var sy = height - 1 - socket.y;

            // En yakın ten pikseli.
            var seed = new Vector2Int(-1, -1);
            var best = float.MaxValue;
            for (var y = Mathf.FloorToInt(sy) - SeedSearch; y <= Mathf.CeilToInt(sy) + SeedSearch; y++)
            for (var x = Mathf.FloorToInt(sx) - SeedSearch; x <= Mathf.CeilToInt(sx) + SeedSearch; x++)
            {
                if (!IsSkin(At(x, y)))
                    continue;
                var d = (x - sx) * (x - sx) + (y - sy) * (y - sy);
                if (d < best)
                {
                    best = d;
                    seed = new Vector2Int(x, y);
                }
            }
            if (seed.x < 0)
                return false;

            // İlk tur soketin çevresinde, ikinci tur ilk turun ortasında: yumruk ortalanır, kola taşmaz.
            var skin = Fill(At, seed, new Vector2(sx, sy), width, height);
            var center = Centroid(skin);
            skin = Fill(At, seed, center, width, height);
            if (skin.Count == 0)
                return false;
            center = Centroid(skin);

            var result = new HashSet<Vector2Int>(skin);
            foreach (var p in skin)
            {
                for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    var q = new Vector2Int(p.x + dx, p.y + dy);
                    if (IsOutline(At(q.x, q.y)) && Vector2.Distance(q, center) <= Radius + 1f)
                        result.Add(q);
                }
            }

            mask.pixels = new Vector2Int[result.Count];
            result.CopyTo(mask.pixels);
            mask.center = new Vector2(flip ? width - 1 - center.x : center.x, height - 1 - center.y);
            return true;
        }

        private static List<Vector2Int> Fill(System.Func<int, int, Color32> at, Vector2Int seed, Vector2 center, int width, int height)
        {
            var found = new List<Vector2Int>();
            var seen = new HashSet<Vector2Int> { seed };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(seed);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                found.Add(p);
                foreach (var step in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                {
                    var q = p + step;
                    if (q.x < 0 || q.y < 0 || q.x >= width || q.y >= height || !seen.Add(q))
                        continue;
                    if (IsSkin(at(q.x, q.y)) && Vector2.Distance(q, center) <= Radius)
                        queue.Enqueue(q);
                }
            }
            return found;
        }

        private static Vector2 Centroid(List<Vector2Int> points)
        {
            if (points.Count == 0)
                return Vector2.zero;
            var sum = Vector2.zero;
            foreach (var p in points)
                sum += p;
            return sum / points.Count;
        }
    }
}
