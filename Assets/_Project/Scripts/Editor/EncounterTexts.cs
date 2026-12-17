using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEditor;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Düşman tanıtım pencerelerinin (EncounterScreen) ilk metinleri. Sahne kurulurken yalnızca boş alanlara yazılır:
    /// sonra Düşman Ayarları'ndan (Tools/Shards/Düşman Ayarları) değiştirilen metin korunur. Elit sayfaları dengedeki
    /// sayılardan kurulur (EncounterScreen.EliteText).
    /// </summary>
    public static class EncounterTexts
    {
        /// <summary>Düşman kimliği -> (ne yapar, nasıl yenilir).</summary>
        public static readonly Dictionary<string, (string text, string tip)> Enemies = new Dictionary<string, (string, string)>
        {
            ["Goblin"] = ("Hızlı ve atak bir yağmacı. Üstüne koşar, çabuk ve sık vurur ama canı azdır.",
                "Kalabalık gelirler; etrafını sarmalarına izin verme, tek tek indir."),
            ["Skeleton"] = ("Yavaş ama sağlam. Paslı kılıcı sert vurur ve seni geriye iter.",
                "Kılıcını kaldırdığını görünce blokla ya da geri çekil, sonra karşılık ver."),
            ["GoblinArcher"] = ("Uzaktan ok atar ve sana yaklaşmaz; üstüne gidersen geri kaçar.",
                "Okları kalkanla karşıla, yuvarlanarak arayı hızla kapat."),
            ["Bat"] = ("Havada uçar ve çok hızlıdır. Isırığı seni birkaç saniye zehirler.",
                "Uçtuğu için çukurları aşar; ısırmak için yaklaştığı anı kolla."),
            ["SkeletonArcher"] = ("Uzaktan sert ve hızlı oklar atan bir iskelet; senden belli bir mesafede durur.",
                "Oklarını blokla ve bir siper arkasından yaklaş."),
            ["GiantSkeleton"] = ("Devasa ve ağır bir iskelet. Yavaş vurur ama tek vuruşu çok acıtır.",
                "Vuruşunu hazırlarken yuvarlanarak kaç, ardından arkasından saldır."),
            ["Slime"] = ("Isırığı asitle zehirler. Ölünce iki küçük ve hızlı balçığa bölünür.",
                "Bölündükten sonra küçükleri hemen temizle, yoksa seni sararlar."),
            ["GoblinBomber"] = ("Üstüne koşar ve fitili ateşler; yerde büyüyen kırmızı daire patlamanın alanıdır.",
                "Fitil yanmadan öldür ya da daireden çık; patlama düşmanları da yakar."),
            ["ShieldSoldier"] = ("Kalkanı, önünden gelen vuruşların çoğunu durdurur; saldırdıktan sonra bir an açık kalır.",
                "Yandan ya da arkadan vur; zehir ve yanma kalkana takılmaz."),
            ["Necromancer"] = ("Kendisi vurmaz; seni görünce yanına iskeletler diriltir ve senden uzak durur.",
                "Önce onu indir; ölünce iskeletleri de dağılır."),
            // Yosunlu Tapınak (SHA-274).
            ["Frogfolk"] = ("Tapınağın bataklık bekçisi. Taş topuzunu ağır indirir ve seni geriye savurur.",
                "Topuzu kalkınca blokla ya da yana çekil; indirdikten sonra bir an açık kalır."),
            ["LizardSpearman"] = ("Mızrağı uzundur; sana yaklaşmadan, kılıcının yetmediği mesafeden dürter.",
                "Dürtüşünü savuştur, sonra hemen dibine gir: yakında mızrağı hantal kalır."),
            ["Sporeling"] = ("Yavaş ve dayanıklıdır; kafa darbesi zehirler. Ölünce yerinde zehirli bir spor bulutu kalır.",
                "Son vuruştan sonra bulutun içinde durma; uzaktan bitirmek daha güvenli."),
            ["LizardJavelineer"] = ("Uzaktan ağır cirit atar; üstüne gidersen geri kaçar.",
                "Atıştan önce kolunu geriye çeker: o an yana kaç ya da blokla, sonra arayı kapat."),
            ["MossGolem"] = ("Oymalı taş levhası önünden gelen vuruşların çoğunu durdurur. Yavaştır ama yumruğu çok ağırdır.",
                "Yandan ya da arkadan vur; yumruğunu savurduktan sonra levhası bir an iner."),
            ["TempleWasp"] = ("Havada uçar ve çok hızlıdır; iğnesi seni birkaç saniye zehirler.",
                "Kırılgandır: sokmak için yaklaştığı an tek vuruş yeter."),
            ["SerpentPriestess"] = ("Kendisi vurmaz; seni görünce yanına zehirli yılanlar çağırır ve senden uzak durur.",
                "Önce onu indir; ölünce yılanları da dağılır."),
            ["Thornvine"] = ("Yerinden kıpırdamaz; uzaktan sık sık diken tükürür.",
                "Bir siperin arkasından yaklaş; dibine girince kaçamaz."),
            ["Mimic"] = ("Sandık kılığına girmiş bir canavar! Açmaya çalışınca canlanır ve sert ısırır.",
                "Öldürünce gerçek bir sandık gibi açılır; ödülünü kaçırma."),
        };

        /// <summary>Boss tanımının asset adı -> (ne yapar, nasıl yenilir).</summary>
        public static readonly Dictionary<string, (string text, string tip)> Bosses = new Dictionary<string, (string, string)>
        {
            ["MadSoldier"] = ("Kılıç savurur, yere vurur ya da duvara kadar hücum eder; her saldırıdan önce uyarı verir. Canı yarıya inince öfkelenir.",
                "Saldırıdan sonraki duraksamada vur; öfkeliyken hücumdan sonra sersemler."),
            ["StoneWarden"] = ("Canlanan dev tapınak heykeli. Teberini savurur; arada yere vurur, yeri sarsan dalgalar yollar ya da hücum eder.",
                "Hücumdan sonra sersemler: en çok hasarı o an vur."),
            ["SerpentMother"] = ("Tapınağın yılan kraliçesi. İki kılıcıyla art arda keser; arada kılıç kasırgası gibi dönerek kovalar ya da kobra gibi atılır.",
                "Dönme ve atılıştan sonra sersemler: en çok hasarı o an vur."),
            ["RootKing"] = ("Tapınağı saran köklerin kralı. Pençesiyle savurur; tavandan dikenli kökler yağdırır, sarmaşığıyla seni kendine bağlar ya da iki yumruğuyla yeri döver. Canı yarıya inince öfkelenir.",
                "Yeşil mühürlerden çık; sarmaşığı fırlatmadan önce kolunu geri çeker, o an yana kaç."),
            ["Minotaur"] = ("Baltasıyla sık vurur; arada dönerek kovalar, hücum eder ya da yeri sarsan dalgalar yollar.",
                "Dönme ve hücumdan sonra sersemler: en çok hasarı o an vur."),
        };

        /// <summary>Boş tanıtım alanlarını doldurur (doluysa dokunmaz).</summary>
        public static void FillMissing()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
            {
                var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (definition != null && Enemies.TryGetValue(definition.id, out var entry) &&
                    Fill(ref definition.encounterText, ref definition.encounterTip, entry))
                    Save(definition);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:BossDefinition"))
            {
                var definition = AssetDatabase.LoadAssetAtPath<BossDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (definition != null && Bosses.TryGetValue(definition.name, out var entry) &&
                    Fill(ref definition.encounterText, ref definition.encounterTip, entry))
                    Save(definition);
            }
        }

        private static bool Fill(ref string text, ref string tip, (string text, string tip) entry)
        {
            var changed = false;
            if (string.IsNullOrWhiteSpace(text))
            {
                text = entry.text;
                changed = true;
            }
            if (string.IsNullOrWhiteSpace(tip))
            {
                tip = entry.tip;
                changed = true;
            }
            return changed;
        }

        private static void Save(UnityEngine.Object asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }
    }
}
