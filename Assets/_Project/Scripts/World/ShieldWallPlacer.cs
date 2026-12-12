using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Meteorit Kalkan'ı yere duvar olarak diker: kalkan yeteneği tuşu (R), kalkanı nişan yönünde oyuncunun önüne
    /// göktaşı barikatı olarak diker; kalkan elden çıkar (blok ve kalkan vuruşu yapılamaz). R ile (ya da yanına gelip E
    /// ile) geri alınır; elde başka kalkan varsa o kalkan yere bırakılır. Duvar yıkılırsa kalkan yere düşer. Bölüm
    /// değişirken duvar sökülür, kalkan (el boşsa) oyuncuya döner. Mor ve turuncu kalkan geniş set olur (nişana dik);
    /// yer dar gelirse sığdığı kadar.
    /// </summary>
    [RequireComponent(typeof(PlayerEquipment))]
    public class ShieldWallPlacer : MonoBehaviour, Gameplay.Player.IAutoSpecialBlocker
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
        private PlayerInputReader input;

        /// <summary>Barikatın taban (çarpışma) boyutu, birim.</summary>
        public static readonly Vector2 WallSize = new Vector2(0.8f, 0.3f);

        public ShieldWall Wall { get; private set; }

        /// <summary>Duvar dikiliyken telefonda kalkan yeteneği kendiliğinden basılmaz (basış duvarı söker; SHA-152).</summary>
        public bool BlocksAutoShieldSpecial => isActiveAndEnabled && Wall != null;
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

        /// <summary>Kalkan yeteneği tuşu (R): duvar yoksa diker, varsa geri alır.</summary>
        public bool UseSpecial()
        {
            if (Wall != null)
            {
                Retrieve(Wall);
                return true;
            }
            return TryPlace();
        }

        /// <summary>Takılı kalkanın tieriyle duvarın genişliği (birim; tek barikattan dar olamaz).</summary>
        public float DesiredWidth => Equipment.Shield != null
            ? Mathf.Max(WallSize.x, Equipment.Shield.EffectValue(EquipmentEffect.WallWidth, Equipment.ShieldTier))
            : WallSize.x;

        /// <summary>Set nişana dik dizilir: nişan yataysa dikey set.</summary>
        public static bool IsVertical(Vector2 aim) => Mathf.Abs(aim.x) > Mathf.Abs(aim.y);

        /// <summary>Kalkanı önüne duvar olarak diker; yer doluysa (duvar, başka nesne) dikmez, set sığmazsa daraltır.</summary>
        public bool TryPlace()
        {
            if (!CanPlace)
                return false;
            var aim = Aim;
            var vertical = IsVertical(aim) && DesiredWidth > WallSize.x;
            // Dikey set daha kalın: oyuncuya değmesin diye biraz daha ileride.
            var position = PlacePosition(transform.position, aim, distance + (vertical ? 0.2f : 0f));
            var width = FitWidth(position, DesiredWidth, vertical);
            if (width <= 0f)
                return false;

            var instance = Instantiate(wallPrefab, position, Quaternion.identity);
            Adopt(instance);
            Wall = instance.GetComponent<ShieldWall>();
            Wall.Place(Equipment.Shield, Equipment.ShieldTier, this, width, vertical, Equipment.ShieldLevel);
            // Takım bonusu kalkan elden çıkmadan (takım tamken).
            if (TryGetComponent(out EquipmentEffects effects))
                effects.OnWallPlaced();
            Equipment.UnequipShield();
            return true;
        }

        /// <summary>Yerin aldığı en geniş set (yarım birim adımlarla daraltılır); tek barikat da sığmazsa 0.</summary>
        private float FitWidth(Vector2 position, float desired, bool vertical)
        {
            for (var width = desired; width > WallSize.x; width -= 0.5f)
            {
                if (!IsBlocked(position, ShieldWall.FootprintOf(width, vertical)))
                    return width;
            }
            return IsBlocked(position, clearance) ? 0f : WallSize.x;
        }

        /// <summary>Duvar tuzak patlamasıyla patladı: kalkan ele döner (elde başka kalkan varsa yere düşer).</summary>
        public void Detonate(ShieldWall wall)
        {
            if (wall == null)
                return;
            if (wall.IsEcho)
            {
                Remove(wall);
                return;
            }
            if (Equipment.Shield == null && wall.Item != null)
                Equipment.Equip(wall.Item, wall.ItemTier, wall.ItemLevel);
            else
                Drop(wall.Item, wall.ItemTier, wall.transform.position, wall.ItemLevel);
            Remove(wall);
        }

        /// <summary>Duvarı geri alır: elde kalkan varsa o yere bırakılır, duvarın kalkanı takılır.</summary>
        public void Retrieve(ShieldWall wall)
        {
            if (wall == null || wall.Item == null || wall.IsEcho)
                return;
            if (Equipment.Shield != null)
                Drop(Equipment.Shield, Equipment.ShieldTier, wall.transform.position, Equipment.ShieldLevel);
            Equipment.Equip(wall.Item, wall.ItemTier, wall.ItemLevel);
            Remove(wall);
        }

        /// <summary>Duvar yıkıldı: kalkan yere düşer (E ile alınır).</summary>
        public void OnWallBroken(ShieldWall wall)
        {
            if (wall == null)
                return;
            if (wall.IsEcho)
            {
                Remove(wall);
                return;
            }
            Drop(wall.Item, wall.ItemTier, wall.transform.position, wall.ItemLevel);
            Remove(wall);
        }

        /// <summary>Bölüm değişirken: duvar sökülür, el boşsa kalkan oyuncuya döner.</summary>
        public void Recall()
        {
            if (Wall == null)
                return;
            if (Equipment.Shield == null && Wall.Item != null && !Wall.IsEcho)
                Equipment.Equip(Wall.Item, Wall.ItemTier, Wall.ItemLevel);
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

        private bool IsBlocked(Vector2 position, Vector2 size)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            var count = Physics2D.OverlapBox(position, size, 0f, filter, Hits);
            for (var i = 0; i < count; i++)
            {
                if (Hits[i] != null && !Hits[i].transform.IsChildOf(transform))
                    return true;
            }
            return false;
        }

        private void OnEnable()
        {
            input = GetComponent<PlayerInputReader>();
            if (input != null)
                input.ShieldSpecialPressed += OnShieldSpecial;
        }

        private void OnDisable()
        {
            if (input != null)
                input.ShieldSpecialPressed -= OnShieldSpecial;
        }

        // Telefonda kalkan yeteneği tuşu yok (SHA-228): duvar kendiliğinden, arkaya (Update).
        private void OnShieldSpecial()
        {
            if (!Core.MobileTuning.Active)
                UseSpecial();
        }

        // ---- Telefon: arkaya yansıma duvar (SHA-228) ----

        /// <summary>Telefonda yakında düşman varken bu aralıkla arkaya duvar dikilir (sn).</summary>
        public const float MobileInterval = 10f;
        /// <summary>Telefondaki duvarın ömrü (sn).</summary>
        public const float MobileWallSeconds = 6f;
        /// <summary>Duvar bu yarıçapta düşman varken dikilir (birim).</summary>
        public const float MobileEnemyRange = 4f;

        private float nextMobileWallAt;
        private float mobileWallEndsAt;

        private void Update()
        {
            if (!Core.MobileTuning.Active)
                return;
            if (Wall != null && Wall.IsEcho && Time.time >= mobileWallEndsAt)
            {
                Remove(Wall);
                return;
            }
            if (Wall != null || Time.time < nextMobileWallAt || !CanPlace ||
                Gameplay.Player.TouchCombatAssist.EnemiesWithin(transform.position, MobileEnemyRange) == 0)
                return;
            nextMobileWallAt = Time.time + MobileInterval;
            TryPlaceEcho();
        }

        /// <summary>
        /// Telefonda: kalkanın yansıması oyuncunun arkasına (nişanın tersine) duvar olur; kalkan elde kalır, oyuncu içinden
        /// geçer, MobileWallSeconds sonra kaybolur. Tier etkileri (yavaşlatma, set, patlama) aynı.
        /// </summary>
        public bool TryPlaceEcho()
        {
            if (!CanPlace)
                return false;
            var back = -Aim;
            var vertical = IsVertical(back) && DesiredWidth > WallSize.x;
            var position = PlacePosition(transform.position, back, distance + (vertical ? 0.2f : 0f));
            var width = FitWidth(position, DesiredWidth, vertical);
            if (width <= 0f)
                return false;
            var instance = Instantiate(wallPrefab, position, Quaternion.identity);
            Adopt(instance);
            Wall = instance.GetComponent<ShieldWall>();
            Wall.IsEcho = true;
            Wall.Place(Equipment.Shield, Equipment.ShieldTier, this, width, vertical, Equipment.ShieldLevel);
            mobileWallEndsAt = Time.time + MobileWallSeconds;
            // Oyuncu duvarın içinden geçer, düşmanlar durur.
            foreach (var own in GetComponentsInChildren<Collider2D>())
                foreach (var part in instance.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(own, part, true);
            if (TryGetComponent(out EquipmentEffects effects))
                effects.OnWallPlaced();
            return true;
        }

        private void Drop(EquipmentDefinition item, EquipmentTier tier, Vector3 position, int level)
        {
            if (item == null || pickupPrefab == null)
                return;
            var instance = Instantiate(pickupPrefab, position, Quaternion.identity);
            Adopt(instance);
            if (instance.TryGetComponent(out EquipmentPickup pickup))
                pickup.SetItem(item, tier, level);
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
