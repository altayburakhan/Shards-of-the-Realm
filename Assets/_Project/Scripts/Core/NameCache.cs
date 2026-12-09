using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Core
{
    /// <summary>
    /// Unity nesnesinin adı, bir kez okunup saklanır. Object.name her okunuşta yeni bir yazı üretir (çöp); karakter
    /// kareleri her karede adıyla arandığı için (el maskesi, saç, zırh katmanı) saklanmış ad kullanılır. Ad sonradan
    /// değişirse eski kalır: yalnız adı değişmeyen asset'ler ve kopyaları için.
    /// </summary>
    public static class NameCache
    {
        private static readonly Dictionary<Object, string> names = new Dictionary<Object, string>();

        public static string Of(Object target)
        {
            if (target == null)
                return string.Empty;
            if (!names.TryGetValue(target, out var name))
            {
                name = target.name;
                names[target] = name;
            }
            return name;
        }
    }
}
