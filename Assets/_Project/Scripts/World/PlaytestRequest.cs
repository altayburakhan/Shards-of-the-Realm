using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Editördeki Map Preview'ın "Sahnede Oyna" isteği: bir sonraki Play'de ilk bölüm bu harita seed'i
    /// ve ayarlarla kurulur. İstek bir kez okunur (TryConsume), sonraki Play normal run olur.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Playtest Request", fileName = "PlaytestRequest")]
    public class PlaytestRequest : ScriptableObject
    {
        [SerializeField] private bool pending;
        [SerializeField] private long mapSeed;
        [SerializeField] private GenerationSettings settings = new GenerationSettings();

        public bool IsPending => pending;

        public void Request(ulong seed, GenerationSettings generationSettings)
        {
            pending = true;
            mapSeed = unchecked((long)seed);
            settings = generationSettings?.Clone() ?? new GenerationSettings();
        }

        /// <summary>Bekleyen isteği iptal eder.</summary>
        public void Cancel() => pending = false;

        /// <summary>Bekleyen istek varsa değerlerini verir ve isteği temizler.</summary>
        public bool TryConsume(out ulong seed, out GenerationSettings generationSettings)
        {
            seed = unchecked((ulong)mapSeed);
            generationSettings = settings.Clone();

            if (!pending)
                return false;

            pending = false;
            return true;
        }
    }
}
