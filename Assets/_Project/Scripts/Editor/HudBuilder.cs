using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Oyun içi HUD'u kurar: sol üstte can çubuğu ve altında yükseltmeler, alt ortada yetenek çubuğu,
    /// sol altta parşömen sayacı. Yazılar piksel font (Press Start 2P) ile.
    /// </summary>
    public static class HudBuilder
    {
        public const string DodgeIconPath = "Assets/_Project/Art/Generated/icon_dodge.png";
        public const string BashIconPath = "Assets/_Project/Art/Generated/icon_bash.png";

        public static readonly Color HealthColor = new Color(0.85f, 0.2f, 0.22f);

        public static Font PixelFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(DamageFontBuilder.SourceFontPath);
            return font != null ? font : UiFactory.DefaultFont();
        }

        public static PlayerHud BuildHealthBar(GameObject canvas, Health health, Font font)
        {
            var root = HudFactory.Rect(canvas.transform, "HealthBar", new Vector2(0f, 1f), new Vector2(8f, -8f), new Vector2(130f, 14f));
            HudFactory.Frame(root);
            var fill = HudFactory.Fill(root, "Fill", HealthColor, 2f);
            var label = HudFactory.Label(root, "Label", font, 8, TextAnchor.MiddleCenter, Color.white);
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var hud = canvas.AddComponent<PlayerHud>();
            hud.Bind(health, label, fill.rectTransform);
            return hud;
        }

        public static SkillBar BuildSkillBar(GameObject canvas, PlayerCombat combat, PlayerDodge dodge, Font font)
        {
            var root = HudFactory.Rect(canvas.transform, "SkillBar", new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(130f, 26f));
            var bar = root.gameObject.AddComponent<SkillBar>();
            bar.Bind(combat, dodge, font, new[]
            {
                SandboxSceneBuilder.LoadSprite(SandboxSceneBuilder.SwordSpritePath),
                SandboxSceneBuilder.LoadSprite(SandboxSceneBuilder.ShieldSpritePath),
                SandboxSceneBuilder.LoadSprite(BashIconPath),
                SandboxSceneBuilder.LoadSprite(DodgeIconPath),
            });
            return bar;
        }

        public static ScrollCounter BuildScrollCounter(GameObject canvas, DungeonRun run, IEnumerable<ScrollDefinition> types, Font font)
        {
            var root = HudFactory.Rect(canvas.transform, "ScrollCounter", Vector2.zero, new Vector2(8f, 8f), new Vector2(90f, 46f));
            var counter = root.gameObject.AddComponent<ScrollCounter>();
            counter.Bind(run, types, font, SandboxSceneBuilder.LoadSprite(DungeonSceneBuilder.ScrollSpritePath));
            return counter;
        }

        public static UpgradeIcons BuildUpgradeIcons(GameObject canvas, PlayerUpgrades upgrades, Font font)
        {
            var root = HudFactory.Rect(canvas.transform, "UpgradeIcons", new Vector2(0f, 1f), new Vector2(8f, -27f), new Vector2(240f, 16f));
            var icons = root.gameObject.AddComponent<UpgradeIcons>();
            icons.Bind(upgrades, font);
            return icons;
        }
    }
}
