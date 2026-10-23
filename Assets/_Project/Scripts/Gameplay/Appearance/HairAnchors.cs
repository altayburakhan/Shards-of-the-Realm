using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Appearance
{
    /// <summary>
    /// Saçın her gövde karesindeki yeri (Tools/character_pipeline/hair_anchors.py -> Data/Characters/hair_anchors.json):
    /// hangi yönün saç katmanı, katmanın ortası (kare pikseli, y aşağı) ve açısı. Takla karelerinde saç kafayla birlikte
    /// döner; kafanın görünmediği karede saç gizlenir. Kare adıyla aranır (boyanmış kopyalar aynı adı taşır).
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Hair Anchors", fileName = "HairAnchors")]
    public class HairAnchors : ScriptableObject
    {
        [Serializable]
        public struct Anchor
        {
            public string body;
            public bool visible;
            /// <summary>Saç katmanının yönü (Facing8).</summary>
            public int direction;
            public Vector2 center;
            public float angle;
        }

        public List<Anchor> anchors = new List<Anchor>();

        private Dictionary<string, Anchor> lookup;

        public bool TryGet(string bodySprite, out Anchor anchor)
        {
            if (lookup == null || lookup.Count != anchors.Count)
            {
                lookup = new Dictionary<string, Anchor>();
                foreach (var a in anchors)
                    lookup[a.body] = a;
            }
            return lookup.TryGetValue(bodySprite ?? string.Empty, out anchor);
        }
    }
}
