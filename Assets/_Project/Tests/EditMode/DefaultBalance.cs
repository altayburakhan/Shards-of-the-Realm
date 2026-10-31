using System;
using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// Testin süresince EnemyBalance'ın koddaki varsayılanlarını geçerli yapar: Unity'den düzenlenen asset testleri bozmasın.
    /// using (new DefaultBalance()) { ... }
    /// </summary>
    public sealed class DefaultBalance : IDisposable
    {
        private readonly EnemyBalance balance = ScriptableObject.CreateInstance<EnemyBalance>();

        public DefaultBalance() => EnemyBalance.Override(balance);

        public void Dispose()
        {
            EnemyBalance.Override(null);
            UnityEngine.Object.DestroyImmediate(balance);
        }
    }
}
