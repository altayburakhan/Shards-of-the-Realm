using System;
using System.Collections.Generic;
using System.IO;
using ShardsOfTheRealm.Gameplay.Animation;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Gövde karelerinin silah/kalkan soketlerini (Data/Characters/body_sockets.json) CharacterSockets asset'ine çevirir.
    /// JSON, karelerdeki elleri ölçen araçla üretildi; her kayıt gövde karesinin adıyla eşleşir.
    /// Piksel/birim oranı görsellerle aynı olsun diye içe aktarıcıdan alınır.
    /// </summary>
    public static class CharacterSocketsBuilder
    {
        public const string JsonPath = "Assets/_Project/Data/Characters/body_sockets.json";
        public const string AssetPath = "Assets/_Project/Data/Characters/BodySockets.asset";

        [Serializable]
        private class JsonFrame
        {
            public string sprite;
            public float wx, wy, wa, sx, sy;
            public bool wf, wv, sf, flip, mirror;
            public int view;
        }

        [Serializable]
        private class JsonRoot
        {
            public float frameCenter = 42f;
            public List<JsonFrame> frames = new List<JsonFrame>();
        }

        public static CharacterSockets GetOrCreate()
        {
            var root = JsonUtility.FromJson<JsonRoot>(File.ReadAllText(JsonPath));
            var frames = new List<SocketFrame>();
            foreach (var f in root.frames)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SandboxSceneBuilder.BodyFramesFolder}{f.sprite}.png");
                if (sprite == null)
                    throw new FileNotFoundException($"Soketteki gövde karesi bulunamadı: {f.sprite}");
                ParseName(f.sprite, out var direction, out var pose);
                frames.Add(new SocketFrame
                {
                    body = sprite,
                    direction = direction,
                    pose = pose,
                    weapon = new Vector2(f.wx, f.wy),
                    weaponAngle = f.wa,
                    weaponFront = f.wf,
                    weaponVisible = f.wv,
                    shield = new Vector2(f.sx, f.sy),
                    shieldFront = f.sf,
                    shieldView = f.view,
                    shieldFlip = f.flip,
                    bodyFlip = f.mirror,
                });
            }

            var asset = AssetDatabase.LoadAssetAtPath<CharacterSockets>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<CharacterSockets>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
            asset.Set(root.frameCenter, PixelArtTextureImporter.CharacterPixelsPerUnit, frames);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        /// <summary>Kare adından (body_&lt;anim&gt;_&lt;yön&gt;_...) yön ve animasyon; koşarken saldırı/kalkan saldırı/kalkan sayılır.</summary>
        public static void ParseName(string spriteName, out int direction, out EquipmentPose pose)
        {
            var parts = spriteName.Split('_');
            direction = parts.Length > 2 ? Array.IndexOf(Facing8.Names, parts[2]) : -1;
            if (direction < 0)
                direction = Facing8.South;
            switch (parts.Length > 1 ? parts[1] : "")
            {
                case "run": pose = EquipmentPose.Run; break;
                case "attack":
                case "runattack": pose = EquipmentPose.Attack; break;
                case "block":
                case "runblock": pose = EquipmentPose.Block; break;
                case "bash": pose = EquipmentPose.Bash; break;
                default: pose = EquipmentPose.Idle; break;
            }
        }

        /// <summary>
        /// body_sockets.json değiştikten sonra (Tools/character_pipeline/rebuild_sockets.py): soketleri yeniden okur,
        /// oyuncu prefab'ı ve Sandbox/Dungeon sahnelerini yeniden kurar.
        /// </summary>
        [MenuItem("Tools/Shards/Rebuild Character Sockets")]
        public static void RebuildAll()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Önce Play modundan çıkın.");
                return;
            }
            AssetDatabase.ImportAsset(JsonPath, ImportAssetOptions.ForceUpdate);
            GetOrCreate();
            var root = SandboxSceneBuilder.DefaultRoot;
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(SandboxSceneBuilder.Build(root), SandboxSceneBuilder.ScenePath(root));
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(DungeonSceneBuilder.Build(root), DungeonSceneBuilder.ScenePath(root));
            Debug.Log("Karakter soketleri ve sahneler yeniden kuruldu.");
        }

    }
}
