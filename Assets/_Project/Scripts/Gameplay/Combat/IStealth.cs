namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Düşmanların hedefi ne kadar kolay fark ettiği (ör. Gölge takımı): AwarenessScale fark etme mesafesinin çarpanı
    /// (1 = normal), HiddenFromRanged true iken okçular yeni ok atamaz.
    /// </summary>
    public interface IStealth
    {
        float AwarenessScale { get; }
        bool HiddenFromRanged { get; }
    }
}
