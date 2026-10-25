using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Meteorit Kalkan'ı yere duvar olarak diker: yakında alınacak bir şey yokken etkileşim tuşu (E), kalkanı nişan
    /// yönünde oyuncunun önüne göktaşı barikatı olarak diker; kalkan elden çıkar (blok ve kalkan vuruşu
    /// yapılamaz). Duvarın yanına gelip E ile geri alınır; elde başka kalkan varsa o kalkan yere bırakılır. Duvar
    /// yıkılırsa kalkan yere düşer. Bölüm değişirken duvar sökülür, kalkan (el boşsa) oyuncuya döner.
    /// </summary>
    [RequireComponent(typeof(PlayerEquipment))]
    public class ShieldWallPlacer : MonoBehaviour, IInteractFallback
    {
        [SerializeField] private GameObject wallPrefab;
        [SerializeField] private GameObject pickupPrefab;
        [Tooltip("Duvarın oyuncudan uzaklığı (birim).")]
        [SerializeField] private float distance = 0.75f;
        [Tooltip("Dikilecek yerde bu boyutta boşluk aranır (birim).")]
        [SerializeField] private Vector2 clearance = WallSize;

        private static readonly Collider2D[] Hits = new Collider2D[8];
        private PlayerEquipment equipment;
        private PlayerCombat combat;
        private PlayerMovement movement;

        /// <summary>Barikatın taban (çarpışma) boyutu, birim.</summary>
        public static readonly Vector2 WallSize = new Vector2(0.8f, 0.3f);

        public ShieldWall Wall { get; private set; }
        public float Distance => distance;

        private PlayerEquipment Equipment => equipment != null ? equipment : equipment = GetComponent<PlayerEquipment>();

        public void Configure(GameObject wall, GameObject pickup)
        {
            wallPrefab = wall;
            pickupPrefab = pickup;
        }

        /// <summary>Takılı kalkan duvar olabiliyor ve yerde başka duvar yok.</summary>
        public bool CanPlace =>
            wallPrefab != null && Wall == null && Equipment.Shield != null &&
            Equipment.Shield.ability == EquipmentAbility.PlaceableWall;

        /// <summary>Duvarın yeri: oyuncunun önünde, nişan yönünde.</summary>
        public static Vector2 PlacePosition(Vector2 origin, Vector2 aim, float distance) =>
            origin + (aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down) * distance;

        public bool TryUse() => TryPlace();

        /// <summary>Kalkanı önüne duvar olarak diker; yer doluysa (duvar, başka nesne) dikmez.</summary>
        public bool TryPlace()
        {
            if (!CanPlace)
                return false;
            var aim = Aim;
            var position = PlacePosition(transform.position, aim, distance);
            if (IsBlocked(position))
                return false;

            var instance = Instantiate(wallPrefab, position, Quaternion.identity);
            Adopt(instance);
            Wall = instance.GetComponent<ShieldWall>();
            Wall.Place(Equipment.Shield, Equipment.ShieldTier, this);
            Equipment.UnequipShield();
            return true;
        }

        /// <summary>Duvarı geri alır: elde kalkan varsa o yere bırakılır, duvarın kalkanı takılır.</summary>
        public void Retrieve(ShieldWall wall)
        {
            if (wall == null || wall.Item == null)
                return;
            if (Equipment.Shield != null)
                Drop(Equipment.Shield, Equipment.ShieldTier, wall.transform.position);
            Equipment.Equip(wall.Item, wall.ItemTier);
            Remove(wall);
        }

        /// <summary>Duvar yıkıldı: kalkan yere düşer (E ile alınır).</summary>
        public void OnWallBroken(ShieldWall wall)
        {
            if (wall == null)
                return;
            Drop(wall.Item, wall.ItemTier, wall.transform.position);
            Remove(wall);
        }

        /// <summary>Bölüm değişirken: duvar sökülür, el boşsa kalkan oyuncuya döner.</summary>
        public void Recall()
        {
            if (Wall == null)
                return;
            if (Equipment.Shield == null && Wall.Item != null)
                Equipment.Equip(Wall.Item, Wall.ItemTier);
            Remove(Wall);
        }

        private Vector2 Aim
        {
            get
            {
                if (combat == null)
                    combat = GetComponent<PlayerCombat>();
                if (combat != null)
                    return combat.Aim;
                if (movement == null)
                    movement = GetComponent<PlayerMovement>();
                return movement != null ? movement.Facing : Vector2.down;
            }
        }

        private bool IsBlocked(Vector2 position)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            var count = Physics2D.OverlapBox(position, clearance, 0f, filter, Hits);
            for (var i = 0; i < count; i++)
            {
                if (Hits[i] != null && !Hits[i].transform.IsChildOf(transform))
                    return true;
            }
            return false;
        }

        private void Drop(EquipmentDefinition item, EquipmentTier tier, Vector3 position)
        {
            if (item == null || pickupPrefab == null)
                return;
            var instance = Instantiate(pickupPrefab, position, Quaternion.identity);
            Adopt(instance);
            if (instance.TryGetComponent(out EquipmentPickup pickup))
                pickup.SetItem(item, tier);
        }

        private void Remove(ShieldWall wall)
        {
            if (wall == Wall)
                Wall = null;
            wall.gameObject.SetActive(false);
            if (Application.isPlaying)
                Destroy(wall.gameObject);
            else
                DestroyImmediate(wall.gameObject);
        }

        // Yerdeki duvar ve bırakılan kalkan bölümün nesneleriyle birlikte temizlensin diye SpawnDirector'a verilir.
        private static void Adopt(GameObject instance)
        {
            var director = FindAnyObjectByType<SpawnDirector>();
            if (director != null)
                director.Adopt(instance);
        }
    }
}
