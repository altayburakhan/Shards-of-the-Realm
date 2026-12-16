using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Oyuncuyu seçili sınıfa göre kurar (tek oyuncu prefabı, iki sınıf). Diğer bileşenlerden önce çalışır ki
    /// PlayerUpgrades temel değerleri sınıfınkinden alsın.
    /// Savaşçı: prefab olduğu gibi. Büyücü: azami can ve hareket hızı büyücünün; kılıç savurma, kalkan, Gerilim,
    /// Kalkan Darbesi ve kalkana bağlı bileşenler kapanır; elinde kılıç yerine Tahta Asa, kalkan görünmez; görünüşü cübbe
    /// (CharacterLook, ClassArmor.For). Takla yerine ışınlanma (PlayerDodge.Blinks). Nişan, iksir ve ekipman
    /// değerleri çalışmaya devam eder. Sol tık büyücüde MageCasting'e gider (temel büyü oku: 4 hasar, 0,4 sn).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerClassLoadout : MonoBehaviour
    {
        [Tooltip("Boşsa menüde seçilen sınıf (PlayerClasses.Selected). Sandbox'ta elle denemek için doldurulabilir.")]
        [SerializeField] private string classOverride = "";
        [Header("Büyücü")]
        [SerializeField] private int mageMaxHealth = 75;
        [SerializeField] private float mageMoveSpeed = 4.2f;
        [Tooltip("Temel büyü okunun hasarı (Güç gibi yükseltmeler bunun üstüne işler).")]
        [SerializeField] private int mageBoltDamage = 4;
        [Tooltip("Temel büyü okunun beklemesi (sn; saldırı hızı yükseltmeleri kısaltır).")]
        [SerializeField] private float mageCastCooldown = 0.4f;
        [Tooltip("Işınlanmanın beklemesi (sn; takla beklemesi yükseltmeleri kısaltır).")]
        [SerializeField] private float mageBlinkCooldown = 2.5f;
        [Tooltip("Büyücünün başlangıç silahı (Tahta Asa); kalkan yuvası boş başlar.")]
        [SerializeField] private Equipment.EquipmentDefinition mageWeapon;
        [Tooltip("Büyücünün başlangıç odağı (kalkan yuvası; boşsa savaşçının kalkanı görünmeden taşınır).")]
        [SerializeField] private Equipment.EquipmentDefinition mageFocus;

        public string ClassId { get; private set; } = PlayerClasses.Warrior;
        public bool IsMage => PlayerClasses.IsMage(ClassId);
        public int MageMaxHealth => mageMaxHealth;
        public float MageMoveSpeed => mageMoveSpeed;

        public void SetMageWeapon(Equipment.EquipmentDefinition weapon) => mageWeapon = weapon;
        public void SetMageFocus(Equipment.EquipmentDefinition focus) => mageFocus = focus;

        public string ClassOverride
        {
            get => classOverride;
            set => classOverride = value ?? "";
        }

        /// <summary>Kurulacak sınıf: elle verilen ya da menüde seçilen.</summary>
        public string ResolveClass() =>
            string.IsNullOrEmpty(classOverride) ? PlayerClasses.Selected ?? PlayerClasses.Warrior : classOverride;

        private void Awake() => Apply(ResolveClass());

        /// <summary>Sınıfı kurar (oyun başında bir kez; testler de çağırır).</summary>
        public void Apply(string classId)
        {
            ClassId = string.IsNullOrEmpty(classId) ? PlayerClasses.Warrior : classId;
            if (TryGetComponent(out PlayerUpgrades upgrades))
                upgrades.SetClassId(ClassId);
            var casting = GetComponent<MageCasting>();
            TryGetComponent(out PlayerDodge dodge);
            if (dodge != null)
                dodge.Blinks = IsMage;
            var echo = GetComponent<MageEcho>();
            if (!IsMage)
            {
                if (casting != null)
                    casting.enabled = false;
                if (echo != null)
                    echo.enabled = false;
                return;
            }
            // Sınıf özelliği: Yankı (Gerilim'in yerine).
            if (echo == null)
                echo = gameObject.AddComponent<MageEcho>();
            echo.enabled = true;
            if (casting == null)
                casting = gameObject.AddComponent<MageCasting>();
            casting.enabled = true;

            if (TryGetComponent(out Health health))
                health.SetMaxHealth(mageMaxHealth);
            if (TryGetComponent(out PlayerMovement movement))
                movement.MoveSpeed = mageMoveSpeed;
            // Takla yerine ışınlanma (3 birim, 2,5 sn; haklar ve takla yükseltmeleri işler).
            if (dodge != null)
                dodge.CooldownSeconds = mageBlinkCooldown;
            if (TryGetComponent(out PlayerCombat combat))
            {
                combat.MeleeEnabled = false;
                combat.SetBaseAttack(mageBoltDamage, mageCastCooldown);
            }

            // Kalkana ve Gerilim'e bağlı savaşçı bileşenleri.
            Disable<ShieldBash>();
            Disable<PlayerGrit>();
            Disable<SwingTrail>();
            Disable<Equipment.ArcaneBubble>();
            Disable<SentinelMasteryVisuals>();
            Disable<MasteryVisuals>();
            // Büyücünün kendi 3. seviye görselleri (SHA-260): kurulum değerleri savaşçınınkinden kopyalanır.
            if (!TryGetComponent(out MageMasteryVisuals mageVisuals) && TryGetComponent(out MasteryVisuals fighterVisuals))
                gameObject.AddComponent<MageMasteryVisuals>().CopyFrom(fighterVisuals);
            foreach (var behaviour in GetComponents<MonoBehaviour>())
            {
                // ShieldWallPlacer World derlemesinde: adıyla kapatılır.
                if (behaviour != null && behaviour.GetType().Name == "ShieldWallPlacer")
                    behaviour.enabled = false;
            }

            // Başlangıç silahı kılıç yerine asa (PlayerEquipment Start'ta takar). Tahta Kalkan yuvada kalır (kalkanı
            // varsayan kodlar bozulmasın) ama görünmez ve kullanılamaz; yerine Odak gelecek (SHA-38).
            if (mageWeapon != null && TryGetComponent(out Equipment.PlayerEquipment equipment))
                equipment.Configure(mageWeapon, mageFocus != null ? mageFocus : equipment.StartingShield);
            if (TryGetComponent(out EquipmentRig rig))
            {
                if (mageWeapon == null && rig.Weapon != null)
                    rig.Weapon.gameObject.SetActive(false);
                if (rig.Shield != null)
                    rig.Shield.gameObject.SetActive(false);
            }
        }

        private void Disable<T>() where T : Behaviour
        {
            if (TryGetComponent(out T component))
                component.enabled = false;
        }
    }
}
