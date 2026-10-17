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
            public bool wf, wv, sf, flip;
            public int view;
        }

        [Serializable]
        private class JsonRoot
        {
            public float frameCenter = 42f;
            public float pixelsPerUnit = 64f;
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
                frames.Add(new SocketFrame
                {
                    body = sprite,
                    weapon = new Vector2(f.wx, f.wy),
                    weaponAngle = f.wa,
                    weaponFront = f.wf,
                    weaponVisible = f.wv,
                    shield = new Vector2(f.sx, f.sy),
                    shieldFront = f.sf,
                    shieldView = f.view,
                    shieldFlip = f.flip,
                });
            }

            var asset = AssetDatabase.LoadAssetAtPath<CharacterSockets>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<CharacterSockets>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
            asset.Set(root.frameCenter, root.pixelsPerUnit, frames);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

    }
}
