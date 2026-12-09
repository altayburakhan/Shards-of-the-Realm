using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Envanterde bir kutu (karakter üstündeki yuva, çanta hücresi ya da parşömen): üstüne gelince ayrıntısı yanında
    /// açılır, çift tıklayınca takılır/çıkarılır, sürükleyip başka bir kutuya ya da pencerenin dışına (yere) bırakılır.
    /// Olayları sahibine (GameMenu) iletir. Sade canlılık (oyun durmuşken de: Time.unscaled*): üstüne gelince kenarı
    /// açılır; sürüklenen parçayı alabilecekse kenarı yavaşça yanıp söner; takılınca bir an parlayıp
    /// zıplar (Pulse), olmayınca kırmızı yanıp titrer (Deny).
    /// </summary>
    public class InventorySlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler,
        IEndDragHandler, IDropHandler, IPointerClickHandler, ISubmitHandler
    {
        public const float PopScale = 0.1f;

        public GameMenu Owner;
        /// <summary>Kutunun kimliği (GameMenu.DollId / BagId / ScrollId).</summary>
        public int Id;
        public Image Background;
        public Image Frame;
        public Image Icon;
        /// <summary>Alttan yükselen soluk tier rengi.</summary>
        public Image Rarity;
        /// <summary>Takınca (beyaz) ya da olmayınca (kırmızı) bir an yanan katman.</summary>
        public Image Flash;
        /// <summary>Boş yuvada ortada yazan adı (çanta hücrelerinde yok).</summary>
        public Text Label;
        /// <summary>Boş küçük yuvada ortadaki çizim (yazı sığmayan kolye ve yüzük).</summary>
        public Image Glyph;

        /// <summary>Kenarın durgun rengi.</summary>
        public Color EdgeColor = InventoryStyle.SlotEdge;
        /// <summary>Telefonun tombul kutusu (SHA-195): kenar tier renginde, güçlü.</summary>
        public bool Chunky;
        public bool Hovered;
        /// <summary>Sürüklenen parçayı alabilir: kenarı yanıp söner.</summary>
        public bool Highlighted;

        private float flash;
        private float pop;
        private float shake;
        private Color flashColor = Color.white;

        public RectTransform Rect => (RectTransform)transform;

        /// <summary>Takıldı / yer değiştirdi: beyaz parlayıp zıplar.</summary>
        public void Pulse() => Burst(Color.white, false);

        /// <summary>Olmadı (ör. çanta dolu, kılıç çıkarılamaz): kırmızı yanıp titrer.</summary>
        public void Deny() => Burst(InventoryStyle.Deny, true);

        private void Burst(Color color, bool denied)
        {
            flashColor = color;
            flash = 1f;
            pop = denied ? 0f : 1f;
            shake = denied ? 1f : 0f;
        }

        /// <summary>Kenarın şu anki rengi (Update de kullanır; düzenleyicide de doğru görünsün diye GameMenu çağırır).</summary>
        public Color CurrentEdge(float time)
        {
            if (Hovered)
                return InventoryStyle.HoverEdge;
            if (Highlighted)
                return Color.Lerp(EdgeColor, InventoryStyle.Gold, 0.5f + 0.5f * Mathf.Sin(time * 6f));
            return EdgeColor;
        }

        /// <summary>
        /// Kolla gezinilebilsin diye görünmez bir Selectable (sahnelerdeki eski kutulara da çalışma anında eklenir):
        /// seçilince ayrıntısı açılır (GamepadNavigator "üstüne gelme" iletir), A takar/çıkarır, X yere bırakır.
        /// </summary>
        private void Awake()
        {
            if (GetComponent<Selectable>() == null)
            {
                var selectable = gameObject.AddComponent<Selectable>();
                selectable.transition = Selectable.Transition.None;
            }
        }

        public void OnSubmit(BaseEventData eventData) => Owner?.OnSlotSubmit(this);

        private void Update()
        {
            if (GamepadNavigator.Active && EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject == gameObject)
            {
                var pad = UnityEngine.InputSystem.Gamepad.current;
                var keyboard = UnityEngine.InputSystem.Keyboard.current;
                if ((pad != null && pad.buttonWest.wasPressedThisFrame) ||
                    (keyboard != null && keyboard.deleteKey.wasPressedThisFrame))
                    Owner?.OnSlotRightClick(this);
            }

            var dt = Time.unscaledDeltaTime;
            flash = Mathf.MoveTowards(flash, 0f, dt * 3f);
            pop = Mathf.MoveTowards(pop, 0f, dt * 5f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 4f);
            if (Frame != null)
                Frame.color = CurrentEdge(Time.unscaledTime);
            if (Flash != null)
            {
                Flash.enabled = flash > 0.01f;
                Flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, flash * flash * 0.5f);
            }
            transform.localScale = Vector3.one * (1f + Mathf.Sin(pop * Mathf.PI) * PopScale);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 60f) * 5f * shake);
        }

        private void OnDisable()
        {
            Hovered = Highlighted = false;
            flash = pop = shake = 0f;
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
            if (Flash != null)
                Flash.enabled = false;
            if (Frame != null)
                Frame.color = CurrentEdge(0f);
        }

        public void OnPointerEnter(PointerEventData eventData) => Owner?.OnSlotEnter(this);

        public void OnPointerExit(PointerEventData eventData) => Owner?.OnSlotExit(this);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Owner?.OnSlotClick(this);
            else if (eventData.button == PointerEventData.InputButton.Right)
                Owner?.OnSlotRightClick(this);
        }

        /// <summary>
        /// Kaydırılan sayfadaki kutu (dik telefonda envanter, SHA-176): dikey sürükleme sayfayı kaydırır, yatay sürükleme
        /// parçayı taşır.
        /// </summary>
        private ScrollRect scroll;
        private bool scrolling;

        public void OnBeginDrag(PointerEventData eventData)
        {
            scroll = GetComponentInParent<ScrollRect>();
            scrolling = scroll != null && Mathf.Abs(eventData.delta.y) > Mathf.Abs(eventData.delta.x);
            if (scrolling)
            {
                scroll.OnInitializePotentialDrag(eventData);
                scroll.OnBeginDrag(eventData);
                return;
            }
            Owner?.OnSlotBeginDrag(this, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (scrolling)
                scroll.OnDrag(eventData);
            else
                Owner?.OnSlotDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (scrolling)
            {
                scrolling = false;
                scroll.OnEndDrag(eventData);
                return;
            }
            Owner?.OnSlotEndDrag(eventData);
        }

        public void OnDrop(PointerEventData eventData) => Owner?.OnSlotDrop(this);
    }
}
