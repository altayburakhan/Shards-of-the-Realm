using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Core.Audio
{
    /// <summary>Bütün ses olaylarının klipleri ve ayarları. AudioBuilder Sfx klasörlerinden kurar.</summary>
    [CreateAssetMenu(menuName = "Shards/Sfx Library", fileName = "SfxLibrary")]
    public class SfxLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public SfxId id;
            public AudioClip[] clips = new AudioClip[0];
            [Tooltip("Klibin ses düzeyi (kliplerin gürlüğü kurulurken eşitlenir).")]
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Temel perde: 1 olduğu gibi; ok için yukarı, düşman savurması için aşağı.")]
            public float pitch = 1f;
            [Tooltip("Her çalışta perde bu kadar rastgele oynar (tekrar eden ses bıktırmasın).")]
            public float pitchJitter = 0.08f;
            [Tooltip("Aynı ses bundan kısa arayla tekrar çalmaz (on para aynı anda toplanınca gürültü olmasın).")]
            public float minInterval = 0.04f;
        }

        public List<Entry> entries = new List<Entry>();

        public Entry Find(SfxId id) => entries.Find(e => e != null && e.id == id);
    }
}
