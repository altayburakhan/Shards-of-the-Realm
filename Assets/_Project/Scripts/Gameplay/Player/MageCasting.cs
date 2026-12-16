using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Büyücünün atışları. Tuşlar 1-4 element çubuğunu (ElementQueue) doldurur; sol tık çubuktaki elementlerin büyüsünü
    /// (ElementSpell: element başına 5 hasar, baskın elementin tipi ve rengi, Ateş yakar, Su yavaşlatıp iter, Yıldırım hızlı,
    /// Toprak ağır ve zırh kırar) atar ve çubuğu boşaltır. Biçim (SpellShape): sol tık ileri (Toprak varsa kaya, yoksa Yıldırım varsa delip geçen ışın,
    /// yoksa koni püskürtme), sağ tık çevrene dışa iten halka; element sayısı boyu büyütür. Çubuk boşken temel büyü oku: nişan yönüne düz giden küçük mermi
    /// (Projectile, oyuncu tarafı), duvarda ya da menzil sonunda söner. Hasar, bekleme, kritik ve saldırı hızı PlayerCombat'ın değerlerinden
    /// (temeli PlayerClassLoadout verir: 4 hasar, 0,4 sn), yani Güç, Keskin Göz ve saldırı hızı yükseltmeleri işler.
    /// Atarken asa savrulur (PlayerCombat.PlayGesture). Yalnızca büyücüde açık (PlayerClassLoadout).
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public partial class MageCasting : MonoBehaviour
    {
        [Tooltip("Okun hızı (birim/sn).")]
        [SerializeField] private float boltSpeed = 10f;
        [Tooltip("Okun menzili (birim).")]
        [SerializeField] private float boltRange = 7f;
        [SerializeField] private float boltKnockback = 1f;
        [Tooltip("Ok oyuncunun merkezinden bu kadar önde doğar (birim).")]
        [SerializeField] private float spawnOffset = 0.45f;
        [Tooltip("Ok ve vuruş parıltısı ışıktan etkilenmesin (unlit).")]
        [SerializeField] private Material glowMaterial;
        [SerializeField] private int sortingOrder = 6;

        /// <summary>Okun dokusu: kodla çizilen küçük parlak top (beyaz çekirdek, renkli iç, koyu kenar).</summary>
        public const int BoltPixels = 7;
        private const float PixelsPerUnit = 52f;
        private static Sprite boltSprite;
        private static readonly Sprite[] elementSprites = new Sprite[ElementRecipes.ElementCount];

        private PlayerCombat combat;
        private readonly ElementQueue queue = new ElementQueue();

        public float BoltSpeed => boltSpeed;
        public float BoltRange => boltRange;

        /// <summary>Element çubuğu (tuşlar 1-4 doldurur, atış boşaltır; HUD dinler).</summary>
        public ElementQueue Queue => queue;

        /// <summary>Son atılan ok (testler ve sonraki biçimler için).</summary>
        public Projectile LastBolt { get; private set; }

        /// <summary>Son atılan element büyüsü (temel okta null).</summary>
        public ElementSpell? LastSpell { get; private set; }

        public void SetGlowMaterial(Material material) => glowMaterial = material;

        /// <summary>Işıktan etkilenmeyen (unlit) malzeme: oyuncunun tepesindeki can çubuğu da kullanır.</summary>
        public Material GlowMaterial => glowMaterial;

        private PlayerDodge dodge;

        private void OnEnable()
        {
            Health.AnyDamaged += OnAnyDamaged;
            Health.AnyDamaged += OnStaffDamaged;
            queue.Combined += OnCombined;
            if (dodge == null)
                dodge = GetComponent<PlayerDodge>();
            if (dodge != null)
                dodge.Blinked += OnBlinked;
            if (Echo != null)
            {
                Echo.GhostSpawned += OnGhostSpawned;
                Echo.GhostFaded += OnGhostFaded;
            }
        }

        private void OnDisable()
        {
            Health.AnyDamaged -= OnAnyDamaged;
            Health.AnyDamaged -= OnStaffDamaged;
            queue.Combined -= OnCombined;
            if (dodge != null)
                dodge.Blinked -= OnBlinked;
            if (echo != null)
            {
                echo.GhostSpawned -= OnGhostSpawned;
                echo.GhostFaded -= OnGhostFaded;
            }
        }

        private void OnBlinked(Vector2 from, Vector2 to)
        {
            BlinkPathStrike(from, to);
            if (Application.isPlaying)
                ShowBlink(from, to);
            LaunchOrbs(to - from);
        }

        /// <summary>Türetme anı: oyuncunun üstünde türeyen elementin renginde kısa parlama ve çınlama.</summary>
        private void OnCombined(int slot, MagicElement result)
        {
            Echo?.Add(MageEcho.PerCombine);
            Spark((Vector2)transform.position + Vector2.up * 0.8f, ElementIcon(result), 0.8f);
            SfxPlayer.Play(SfxId.ArcaneEcho, transform.position);
        }

        private PlayerCombat Combat => combat != null ? combat : combat = GetComponent<PlayerCombat>();

        /// <summary>Çubuğa element ekler (doluysa en eskisi düşer). Kapalıyken eklemez.</summary>
        public void AddElement(MagicElement element)
        {
            if (!isActiveAndEnabled)
                return;
            SyncBar();
            queue.Add(element);
        }

        /// <summary>Son atışın biçimi.</summary>
        public SpellForm? LastForm { get; private set; }

        /// <summary>Son biçimli atışın (püskürtme, ışın, halka) vurduğu düşmanlar (testler).</summary>
        public System.Collections.Generic.IReadOnlyList<Health> LastHits => hits;

        private readonly System.Collections.Generic.List<Health> hits = new System.Collections.Generic.List<Health>();

        /// <summary>Sol tık: ileri atar (boş çubukta temel ok; Toprak/Kristal/Magma ağır mermi, Yıldırım/Fırtına ışın, yoksa püskürtme).</summary>
        public bool TryCastForward() => TryCast(false);

        /// <summary>Sağ tık: çubuktaki elementleri çevrene halka olarak atar (boş çubukta hiçbir şey).</summary>
        public bool TryCastAround() => TryCast(true);

        /// <summary>
        /// Atar: çubuktaki elementlerin büyüsü (çubuk boşalır, bekleme element sayısıyla uzar) ya da temel ok. Bekleme
        /// dolmadıysa ya da atılacak bir şey yoksa atmaz.
        /// </summary>
        public bool TryCast(bool around)
        {
            // Asa + Odak takımı: her n. atışın başında çubuğa takımın türetilmiş elementi gelir.
            if (isActiveAndEnabled && Combat.AttackCooldownRemaining <= 0f)
                ApplyStaffSet();
            return Cast(queue.Build(), around, true, 1f);
        }

        /// <summary>Tarif yuvası sayısı (Z, R).</summary>
        public const int RecipeSlots = 2;
        /// <summary>Tarif atışı elle dizmekten bu kadar uzun bekler (bekleme çarpanı).</summary>
        public const float RecipeCooldownMultiplier = 1.3f;

        private readonly MagicElement[][] recipes = new MagicElement[RecipeSlots][];

        /// <summary>Tarif kaydedildi ya da atıldı (yuva): HUD.</summary>
        public event System.Action<int> RecipeChanged;
        public event System.Action<int> RecipeCast;
        /// <summary>Büyü atıldı: çubuktan/tariften gelen büyü (boş çubukta null: temel ok) ve çevreye mi atıldığı (ipuçları).</summary>
        public event System.Action<ElementSpell?, bool> SpellCast;

        /// <summary>Yuvadaki tarif (boşsa null).</summary>
        public System.Collections.Generic.IReadOnlyList<MagicElement> Recipe(int slot) =>
            slot >= 0 && slot < RecipeSlots ? recipes[slot] : null;

        /// <summary>Çubuktaki dizilimi yuvaya kaydeder (çubuk boşsa kaydetmez). Çubuk bozulmaz.</summary>
        public bool SaveRecipe(int slot)
        {
            if (slot < 0 || slot >= RecipeSlots || queue.IsEmpty)
                return false;
            recipes[slot] = new System.Collections.Generic.List<MagicElement>(queue.Elements).ToArray();
            RecipeChanged?.Invoke(slot);
            if (Application.isPlaying)
                SfxPlayer.Play(SfxId.ScrollPickup, transform.position);
            return true;
        }

        /// <summary>Yuvadaki tarifi ileri atar; çubuktaki elementlere dokunmaz, biraz daha uzun bekletir.</summary>
        public bool TryCastRecipe(int slot)
        {
            var recipe = Recipe(slot);
            if (recipe == null || recipe.Count == 0)
                return false;
            if (!Cast(new ElementSpell(recipe), false, false, RecipeMultiplier))
                return false;
            RecipeCast?.Invoke(slot);
            return true;
        }

        private bool Cast(ElementSpell? spell, bool around, bool fromQueue, float cooldownMultiplier)
        {
            if (!isActiveAndEnabled)
                return false;
            var form = SpellShape.For(spell, around);
            if (!form.HasValue || !Combat.TryUseAttackTimer())
                return false;
            var aim = Combat.Aim.sqrMagnitude > 0.0001f ? Combat.Aim.normalized : Vector2.down;
            // Büyücü giysileri: dolu Yıldız Yükü / takımlı Pusu element büyüsünü kesin kritik yapar.
            var critical = Combat.RollCritical() || (spell.HasValue && WearGear != null && WearGear.MageForcedCrit);
            var crit = critical ? Combat.CritDamageMultiplier : 1f;
            LastSpell = spell;
            LastForm = form;
            int damage;
            if (spell.HasValue)
            {
                // Geniş Çubuk 3 / Kadim Asa: dolu çubukla atış güçlü (tarif atışı çubuğa bakmaz).
                var wasFull = fromQueue && queue.IsFull;
                var fullBar = wasFull
                    ? 1f + Stat(Upgrades.PlayerStat.FullBarDamage) + GearEffect(EquipmentEffect.StaffFullBarDamage) : 1f;
                if (fromQueue)
                    queue.Clear();
                var power = Combat.BaseAttackDamage > 0 ? Combat.AttackDamage / Combat.BaseAttackDamage : 1f;
                var wear = WearGear != null ? WearGear.MageSpellMultiplier : 1f;
                damage = Mathf.RoundToInt(SpellDamage(spell.Value, power) * crit * fullBar * wear * StaffSpellMultiplier(spell.Value));
                OnElementalistCast(spell.Value);
                // Asa: atıştan sonra çubuğa elementinden bedava bir tane.
                if (fromQueue)
                    AddStaffElement();
                // Kadim takımı: dolu çubukla atışın ek beklemesi kısa.
                var extra = spell.Value.CooldownFactor * cooldownMultiplier - 1f;
                if (wasFull && extra > 0f)
                    extra *= 1f - Mathf.Clamp01(SetGearEffect(EquipmentEffect.SetFullBarHaste));
                Combat.DelayAttack(Combat.AttackCooldownSeconds * extra);
                StaffOnCast();
            }
            else
            {
                damage = Mathf.RoundToInt(Combat.AttackDamage * crit);
                FeedCombo();
            }
            // Hızlı Söz (Rünbilimci): rün açıkken her atış güçlü (SHA-217).
            if (RunesActive)
                damage = Mathf.RoundToInt(damage * (1f + Stat(Upgrades.PlayerStat.RunePower)));
            lastDamage = damage;
            lastCritical = critical;
            Release(spell, form.Value, transform.position, aim, damage, critical);
            // Yankı hayaletleri aynı büyüyü kendi yerlerinden atar (imleç varsa ona doğru, yoksa aynı yöne).
            if (Echo != null)
            {
                var cursor = Input != null ? Input.CursorWorld : null;
                foreach (var ghost in new System.Collections.Generic.List<Vector2>(Echo.ActiveGhosts))
                {
                    var ghostAim = aim;
                    if (cursor.HasValue && (cursor.Value - ghost).sqrMagnitude > 0.04f)
                        ghostAim = (cursor.Value - ghost).normalized;
                    StartCoroutine(EchoRelease(spell, form.Value, ghost, ghostAim, damage, critical));
                }
            }
            Combat.PlayGesture();
            SpellCast?.Invoke(spell, around);
            return true;
        }

        private MageEcho echo;
        private PlayerInputReader input;
        private ShardsOfTheRealm.Gameplay.Equipment.WearEffects wearEffects;

        /// <summary>Giysilerin büyüye eklemeleri (Sakin Zihin, Ay Işığı, Yıldız Yükü, Pusu...).</summary>
        private ShardsOfTheRealm.Gameplay.Equipment.WearEffects WearGear => wearEffects != null ? wearEffects : wearEffects = GetComponent<ShardsOfTheRealm.Gameplay.Equipment.WearEffects>();

        /// <summary>Son atış kritik miydi (SpellCast dinleyenler için).</summary>
        public bool LastCastCritical => lastCritical;
        private MageEcho Echo => echo != null ? echo : echo = GetComponent<MageEcho>();
        private PlayerInputReader Input => input != null ? input : input = GetComponent<PlayerInputReader>();

        /// <summary>
        /// Hayaletin tekrarı EchoDelay sonra çıkar: gerçek bir yankı gibi duyulsun ve düşmanların vuruş sonrası kısa
        /// dokunulmazlığına (0,15 sn) takılmasın.
        /// </summary>
        public const float EchoDelay = 0.2f;

        private System.Collections.IEnumerator EchoRelease(ElementSpell? spell, SpellForm form, Vector2 at, Vector2 aim,
            int damage, bool critical)
        {
            yield return new WaitForSeconds(EchoDelay);
            Release(spell, form, at, aim, damage, critical);
        }

        /// <summary>Büyüyü center noktasından salar (oyuncunun ya da Yankı hayaletinin yeri).</summary>
        private void Release(ElementSpell? spell, SpellForm form, Vector2 center, Vector2 aim, int damage, bool critical)
        {
            var origin = center + aim * spawnOffset;
            hits.Clear();
            if (!spell.HasValue)
            {
                LaunchForward(null, false, center, origin, aim, damage, critical);
                SfxPlayer.Play(SfxId.ArrowShoot, center);
                return;
            }
            var value = spell.Value;
            switch (form)
            {
                case SpellForm.Boulder:
                    LaunchForward(value, true, center, origin, aim, damage, critical);
                    break;
                case SpellForm.Beam:
                    CastBeam(origin, aim, value, damage, critical, center);
                    break;
                case SpellForm.Spray:
                    CastSpray(origin, aim, value, damage, critical, center);
                    break;
                default:
                    CastRing(value, damage, critical, center);
                    break;
            }
            ReleaseTriples(value, form, center, aim);
            SfxPlayer.Play(CastSound(form, value), center);
        }

        /// <summary>Koni püskürtme: önündeki yayın içindeki (duvar arkası değil) bütün düşmanlara anında vurur.</summary>
        private void CastSpray(Vector2 origin, Vector2 aim, ElementSpell spell, int damage, bool critical, Vector2 center)
        {
            var length = SpellShape.SprayLength(spell);
            // Çatallanma: püskürtme genişler.
            var arc = Mathf.Min(300f, SpellShape.SprayArcDegrees(spell) * (1f + 0.5f * StatInt(Upgrades.PlayerStat.ForkCount)));
            MeleeHitScanner.FindTargets(center, aim, length, arc, Faction.Enemy, hits);
            Strike(spell, damage, critical, aim, false, center);
            if (ShowSpray(origin, aim, length, arc, spell.Dominant))
                return;
            var sprite = ElementSprite(spell.Dominant);
            var motes = 6 + 3 * spell.Count;
            for (var i = 0; i < motes; i++)
            {
                var angle = Mathf.Lerp(-arc / 2f, arc / 2f, motes == 1 ? 0.5f : i / (motes - 1f)) + Random.Range(-5f, 5f);
                var dir = (Vector2)(Quaternion.Euler(0f, 0f, angle) * aim);
                Mote(origin, dir * length * Random.Range(0.7f, 1f), sprite, 0.22f, 0.8f, 1.6f);
            }
        }

        private readonly System.Collections.Generic.List<Health> chainCandidates = new System.Collections.Generic.List<Health>();

        /// <summary>
        /// Fırtına: ışının vurduğu her düşmandan ChainRange içindeki, henüz vurulmamış en yakın düşmana sıçrar (ChainJumps
        /// kez); ıslak (Su ile yavaşlamış) düşmana iki kat uzaktan sıçrar.
        /// </summary>
        private void Chain(ElementSpell spell, int damage, bool critical)
        {
            var struck = new System.Collections.Generic.List<Health>(hits);
            var queueIndex = 0;
            var jumps = 0;
            // Fırtına Kalbi: ek sıçrama, her sıçramada güçlenme, değdiğine Yüklü izi.
            var perTarget = spell.ChainJumps + StatInt(Upgrades.PlayerStat.ChainBonusJumps) +
                Mathf.RoundToInt(GearEffect(Equipment.EquipmentEffect.FocusChainJumps));
            var growth = Stat(Upgrades.PlayerStat.ChainGrowth);
            var charge = Stat(Upgrades.PlayerStat.ChainCharge) > 0f;
            var depth = new System.Collections.Generic.Dictionary<Health, int>();
            while (queueIndex < struck.Count && jumps < perTarget * Mathf.Max(1, hits.Count))
            {
                var from = struck[queueIndex++];
                if (from == null)
                    continue;
                var budget = perTarget;
                depth.TryGetValue(from, out var fromDepth);
                Vector2 at = from.transform.position;
                MeleeHitScanner.FindTargets(at, Vector2.zero, ElementSpell.ChainRange * 2f, 360f, Faction.Enemy, chainCandidates);
                chainCandidates.Sort((a, b) => ((Vector2)a.transform.position - at).sqrMagnitude
                    .CompareTo(((Vector2)b.transform.position - at).sqrMagnitude));
                foreach (var next in chainCandidates.ToArray())
                {
                    if (budget <= 0)
                        break;
                    if (struck.Contains(next))
                        continue;
                    Vector2 to = next.transform.position;
                    var reach = ElementMarks.HasMark(next, MagicElement.Water) || Chill.IsSlowedNow(next)
                        ? ElementSpell.ChainRange * 2f : ElementSpell.ChainRange;
                    if ((to - at).sqrMagnitude > reach * reach || !LineOfSight.IsClear(at, to, next.transform))
                        continue;
                    budget--;
                    jumps++;
                    struck.Add(next);
                    depth[next] = fromDepth + 1;
                    var jumpDamage = Mathf.RoundToInt(damage * Mathf.Pow(1f + growth, fromDepth + 1));
                    Hit(spell, next, jumpDamage, critical, (to - at).normalized);
                    if (charge && !next.IsDead)
                        ElementMarks.On(next).Paint(MagicElement.Lightning);
                    ShowBolt(at, to, SpellShape.BeamWidth * 0.7f, spell.Dominant);
                }
            }
            SfxPlayer.Play(SfxId.LightningChain, transform.position);
        }

        /// <summary>Halka: oyuncunun çevresindeki bütün düşmanlara vurur ve onları dışa iter.</summary>
        private void CastRing(ElementSpell spell, int damage, bool critical, Vector2 center)
        {
            if (TryOrbit(spell, damage, critical, center))
                return;
            var radius = SpellShape.RingReach(spell);
            MeleeHitScanner.FindTargets(center, Vector2.zero, radius, 360f, Faction.Enemy, hits);
            Strike(spell, damage, critical, Vector2.zero, true, center);
            // Buhar çevrende bulut olur (içindekiler kör), Magma yanan zemin.
            if (spell.CloudSeconds > 0f)
            {
                var blind = spell.BlindSeconds;
                DressZone(MageZone.Spawn(center, radius, spell.CloudSeconds, ElementColor(MagicElement.Steam), glowMaterial,
                    sortingOrder, target => Blind.Apply(target, ElementSpell.MissChance, Mathf.Min(blind, 1f))), MagicElement.Steam);
            }
            if (spell.GroundSeconds > 0f)
                Ground(center, spell, radius);
            ShowRing(center, radius, spell.Dominant);
        }

        /// <summary>hits'teki düşmanlara vurur (duvar arkasındakiler hariç); outward ise itme oyuncudan dışa doğru.</summary>
        private void Strike(ElementSpell spell, int damage, bool critical, Vector2 direction, bool outward, Vector2 from)
        {
            for (var i = hits.Count - 1; i >= 0; i--)
            {
                var target = hits[i];
                Vector2 at = target.transform.position;
                // Kamp: Duvardan Geçen Büyü.
                if (!Combat.AttackThroughWalls && !LineOfSight.IsClear(from, at, target.transform))
                {
                    hits.RemoveAt(i);
                    continue;
                }
                var push = outward || direction.sqrMagnitude < 0.0001f ? (at - from).normalized : direction;
                Hit(spell, target, damage, critical, push);
            }
        }

        /// <summary>
        /// Bir düşmana büyünün vuruşu ve etkileri. Gök Gürültüsü itmeyi sersemletmeyle birlikte verir (Stagger), zırhı
        /// Kristal yok sayar.
        /// </summary>
        private void Hit(ElementSpell spell, Health target, int damage, bool critical, Vector2 push)
        {
            var knockback = spell.Knockback(boltKnockback);
            var stun = spell.StunSeconds;
            damage = PoisonScaled(target, damage);
            target.TakeDamage(new DamageInfo(damage, push, stun > 0f ? 0f : knockback, gameObject, critical,
                DamageKind.Hit, spell.IgnoresArmor, spell.Type));
            if (stun > 0f && !target.IsDead && target.TryGetComponent(out Stagger stagger))
                stagger.Apply(push * knockback, target.KnockbackSeconds, stun);
            Affect(spell, target);
        }

        /// <summary>Magma'nın yanan zemini: içindekiler her tıkta yanar (yanığı tazelenir).</summary>
        private void Ground(Vector2 center, ElementSpell spell, float radius = 0f)
        {
            var burnDps = spell.BurnDamagePerSecond;
            var source = gameObject;
            DressZone(MageZone.Spawn(center, radius > 0f ? radius : spell.GroundRadius, spell.GroundSeconds,
                ElementColor(MagicElement.Magma), glowMaterial, sortingOrder,
                target => Burn.Ignite(target, ElementSpell.BurnBaseSeconds, Mathf.Max(1, burnDps), source)), MagicElement.Magma);
        }

        /// <summary>Biçime ve baskın elemente göre atış sesi.</summary>
        private static SfxId CastSound(SpellForm form, ElementSpell spell)
        {
            switch (spell.Dominant)
            {
                case MagicElement.Thunder: return SfxId.SoundWave;
                case MagicElement.Fire:
                case MagicElement.Magma: return form == SpellForm.Boulder ? SfxId.EmberBurst : SfxId.MagmaSpray;
                case MagicElement.Water:
                case MagicElement.Steam:
                case MagicElement.Poison: return form == SpellForm.Ring ? SfxId.IceWave : SfxId.WaterJet;
                case MagicElement.Lightning:
                case MagicElement.Storm: return SfxId.LightningStrike;
                case MagicElement.Crystal:
                case MagicElement.Prism: return SfxId.StarBurst;
                case MagicElement.RotFlame: return SfxId.MagmaSpray;
                case MagicElement.StormCloud: return SfxId.LightningStrike;
                default: return form == SpellForm.Ring ? SfxId.ArcaneWave : SfxId.DwarfSlam;
            }
        }

        /// <summary>Geçici görsel: verilen yol boyunca ilerleyip büyüyen ve solan element küreciği.</summary>
        private void Mote(Vector2 from, Vector2 travel, Sprite sprite, float seconds, float startScale, float endScale)
        {
            if (!Application.isPlaying)
                return;
            var mote = new GameObject("MageMote");
            mote.transform.position = from;
            var renderer = mote.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            if (glowMaterial != null)
                renderer.sharedMaterial = glowMaterial;
            var fx = mote.AddComponent<MoteFly>();
            fx.Velocity = travel / seconds;
            fx.Seconds = seconds;
            fx.StartScale = startScale;
            fx.EndScale = endScale;
        }

        /// <summary>Geçici görsel: kısa süre görünüp incelerek sönen ışın çizgisi.</summary>
        private void Line(Vector2 from, Vector2 to, float width, Color color)
        {
            if (!Application.isPlaying)
                return;
            var go = new GameObject("MageBeam");
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.numCapVertices = 2;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            line.sharedMaterial = glowMaterial != null ? glowMaterial : shader != null ? new Material(shader) : null;
            line.sortingOrder = sortingOrder;
            var fade = go.AddComponent<BeamFade>();
            fade.Width = width;
            fade.Color = color;
        }

        /// <summary>Tepkimenin hasarı (türetilmiş element kadar, Güç oranıyla).</summary>
        public int ReactionDamage =>
            Mathf.Max(1, Mathf.RoundToInt(ElementSpell.DerivedDamage * ElementPowerFactor * SpellDamageScale *
                                          (Combat.BaseAttackDamage > 0 ? Combat.AttackDamage / Combat.BaseAttackDamage : 1f)));

        /// <summary>Büyü Gücü (Elementçi, SHA-217): element büyüsü, tepkime, yanık ve zehir hasarı çarpanı.</summary>
        public float ElementPowerFactor => 1f + Stat(Upgrades.PlayerStat.ElementPower);

        /// <summary>Rün açık mı (Rünbilimci yükseltmelerinden biri alınmış): Hızlı Söz'ün hasarı buna bağlı.</summary>
        public bool RunesActive =>
            StatInt(Upgrades.PlayerStat.ForkCount) > 0 || StatInt(Upgrades.PlayerStat.BounceCount) > 0 ||
            StatInt(Upgrades.PlayerStat.OrbitOrbs) > 0 || Stat(Upgrades.PlayerStat.DelaySeconds) > 0f ||
            Stat(Upgrades.PlayerStat.MirrorSeconds) > 0f;

        // Tepkimenin kendi listesi (zincir/ışın döngüsünün içinden çağrılabilir).
        private readonly System.Collections.Generic.List<Health> reactionTargets = new System.Collections.Generic.List<Health>();

        // Tepkime ve güçlenen iz değerleri.
        public const float ReactionCloudRadius = 1.3f;
        public const float ReactionCloudSeconds = 3f;
        public const float ReactionGroundRadius = 1.1f;
        public const float ReactionGroundSeconds = 3f;
        public const float ReactionStormRange = 4f;
        public const float ReactionThunderRadius = 1.6f;
        public const float ReactionThunderStun = 0.8f;
        public const float ReactionThunderPush = 5f;
        public const float WetFreezeSeconds = 1f;
        public const int ChargedBonusDamage = 3;
        public const float GroundedExtraBreak = 0.3f;
        public const string GroundedKey = "mage_earth_mark";

        /// <summary>Büyünün etkileri, ardından iz: aynı element izi güçlendirir, başkası tepkimeye sokar.</summary>
        private void Affect(ElementSpell spell, Health target)
        {
            ApplyEffects(spell, target, gameObject, BurnStackLimit, BurnDurationMultiplier, ElementPowerFactor);
            if (target == null || target.IsDead || target.Faction != Faction.Enemy)
                return;
            if (spell.Has(MagicElement.RotFlame))
                RotCarrier.Mark(target, gameObject);
            var marks = ElementMarks.On(target);
            var outcome = marks.Receive(spell.Dominant, out var reaction, MarkSecondsFor(spell.Dominant));
            if (outcome == MarkOutcome.Strengthened)
                Strengthen(ElementMarks.MarkOf(spell.Dominant) ?? spell.Dominant, target, spell);
            else if (outcome == MarkOutcome.Reacted)
                React(reaction, target);
        }

        /// <summary>
        /// Aynı element ikinci kez: Yanık iki kat yanar, Islak 1 sn donar, Yüklü ek yıldırım çarpar, Toprakta zırh daha
        /// çok kırılır, Zehirli zehir uzar.
        /// </summary>
        private void Strengthen(MagicElement mark, Health target, ElementSpell spell)
        {
            switch (mark)
            {
                case MagicElement.Fire:
                    Burn.IgniteStacking(target, ElementSpell.BurnBaseSeconds + 1f, 2 * Mathf.Max(1, spell.BurnDamagePerSecond),
                        gameObject, BurnStackLimit);
                    break;
                case MagicElement.Water:
                    Chill.On(target).Freeze(WetFreezeSeconds);
                    break;
                case MagicElement.Lightning:
                    target.TakeDamageOverTime(ChargedBonusDamage, gameObject, DamageKind.Hit, DamageType.Lightning);
                    break;
                case MagicElement.Earth:
                    DamageResistances.On(target.gameObject).ShredFor(GroundedKey, DamageType.Physical, GroundedExtraBreak,
                        ElementSpell.ArmorBreakSeconds);
                    break;
                case MagicElement.Poison:
                    target.BlockHealing(ElementSpell.HealBlockSeconds * 2f);
                    break;
            }
        }

        /// <summary>
        /// Tepkime (iz + başka element, türetme tablosuyla): düşmanın üstünde türetilen elementin etkisi ve tepkime hasarı.
        /// Buhar bulutu, Zehir (güçlü, iyileşme yok), Magma yanan zemini, Fırtına bütün ıslak düşmanlara zincir, Gök
        /// Gürültüsü çevresini sersemletip iter, Kristal zırhı yok sayan ağır vuruş.
        /// </summary>
        public void React(MagicElement reaction, Health target)
        {
            if (target == null)
                return;
            Vector2 at = target.transform.position;
            var damage = ReactionDamage;
            var source = gameObject;
            switch (reaction)
            {
                case MagicElement.Steam:
                    DressZone(MageZone.Spawn(at, ReactionCloudRadius, ReactionCloudSeconds, ElementColor(MagicElement.Steam),
                        glowMaterial, sortingOrder, t => Blind.Apply(t, ElementSpell.MissChance, 1f)), MagicElement.Steam);
                    target.TakeDamageOverTime(damage, source, DamageKind.Hit, DamageType.Water);
                    break;
                case MagicElement.Poison:
                    var poison = target.TryGetComponent(out Poison existing) ? existing : target.gameObject.AddComponent<Poison>();
                    poison.Extend(ElementSpell.PoisonBaseSeconds + 2f, 2 * ElementSpell.PoisonDamagePerPoison, 1f, source);
                    target.BlockHealing(ElementSpell.HealBlockSeconds * 1.5f);
                    target.TakeDamageOverTime(damage, source, DamageKind.Hit, DamageType.Poison);
                    break;
                case MagicElement.Magma:
                    DressZone(MageZone.Spawn(at, ReactionGroundRadius, ReactionGroundSeconds, ElementColor(MagicElement.Magma),
                        glowMaterial, sortingOrder,
                        t => Burn.Ignite(t, ElementSpell.BurnBaseSeconds, ElementSpell.BurnDamagePerMagma, source)), MagicElement.Magma);
                    target.TakeDamageOverTime(damage, source, DamageKind.Hit, DamageType.Fire);
                    break;
                case MagicElement.Storm:
                    StormChain(target, damage);
                    break;
                case MagicElement.Thunder:
                    MeleeHitScanner.FindTargets(at, Vector2.zero, ReactionThunderRadius, 360f, Faction.Enemy, reactionTargets);
                    foreach (var other in reactionTargets.ToArray())
                    {
                        if (other == null || other.IsDead)
                            continue;
                        Vector2 to = other.transform.position;
                        var away = (to - at).sqrMagnitude > 0.0001f ? (to - at).normalized : Vector2.zero;
                        other.TakeDamageOverTime(damage, source, DamageKind.Hit, DamageType.Sound);
                        if (!other.IsDead && other.TryGetComponent(out Stagger stagger))
                            stagger.Apply(away * ReactionThunderPush, other.KnockbackSeconds, ReactionThunderStun);
                    }
                    break;
                default:
                    target.TakeDamageOverTime(Mathf.RoundToInt(damage * 1.5f), source, DamageKind.Hit, DamageType.Physical);
                    DamageResistances.On(target.gameObject).ShredFor(GroundedKey, DamageType.Physical, GroundedExtraBreak,
                        ElementSpell.ArmorBreakSeconds);
                    break;
            }
            CampReactionPerks(target, at, damage);
            ShowReaction(at, reaction);
            SfxPlayer.Play(ReactionSound(reaction), at);
            Echo?.Add(MageEcho.PerReaction);
        }

        /// <summary>Fırtına tepkimesi: bu düşmandan başlayıp ReactionStormRange içindeki bütün ıslak düşmanlara sıçrar (ıslaklık harcanır).</summary>
        private void StormChain(Health first, int damage)
        {
            var visited = new System.Collections.Generic.List<Health> { first };
            first.TakeDamageOverTime(damage, gameObject, DamageKind.Hit, DamageType.Lightning);
            for (var i = 0; i < visited.Count; i++)
            {
                var from = visited[i];
                if (from == null)
                    continue;
                Vector2 at = from.transform.position;
                MeleeHitScanner.FindTargets(at, Vector2.zero, ReactionStormRange, 360f, Faction.Enemy, reactionTargets);
                foreach (var next in reactionTargets.ToArray())
                {
                    if (visited.Contains(next) || !next.TryGetComponent(out ElementMarks marks) || !marks.Has(MagicElement.Water))
                        continue;
                    Vector2 to = next.transform.position;
                    if (!LineOfSight.IsClear(at, to, next.transform))
                        continue;
                    visited.Add(next);
                    marks.Consume();
                    next.TakeDamageOverTime(damage, gameObject, DamageKind.Hit, DamageType.Lightning);
                    ShowBolt(at, to, SpellShape.BeamWidth * 0.7f, MagicElement.Storm);
                    ShowImpact(to, MagicElement.Storm, 1f);
                }
            }
        }

        /// <summary>Geçici görsel: noktadan dışa saçılan element kürecikleri.</summary>
        private void Burst(Vector2 center, float radius, MagicElement element)
        {
            var sprite = ElementSprite(element);
            const int motes = 12;
            for (var i = 0; i < motes; i++)
            {
                var dir = (Vector2)(Quaternion.Euler(0f, 0f, i * 360f / motes) * Vector2.right);
                Mote(center, dir * radius, sprite, 0.22f, 1f, 1.5f);
            }
        }

        /// <summary>Saniye başı hasar çarpanla (en az 1).</summary>
        private static int Scaled(int perSecond, float multiplier) => Mathf.Max(1, Mathf.RoundToInt(perSecond * multiplier));

        private static SfxId ReactionSound(MagicElement reaction) => reaction switch
        {
            MagicElement.Steam => SfxId.WaterJet,
            MagicElement.Poison => SfxId.VineLash,
            MagicElement.Magma => SfxId.EmberBurst,
            MagicElement.Storm => SfxId.LightningChain,
            MagicElement.Thunder => SfxId.SoundWave,
            _ => SfxId.StarBurst,
        };

        /// <summary>
        /// Elementlerin düşmana etkisi: Ateş/Magma yakar, Su yavaşlatır, Toprak zırhı (fiziksel direnci) kırar, Buhar kör
        /// eder, Zehir birikir ve iyileşmeyi durdurur.
        /// </summary>
        public static void ApplyEffects(ElementSpell spell, Health target, GameObject source, int burnStacks = 1,
            float burnDuration = 1f, float dotMultiplier = 1f)
        {
            if (target == null || target.IsDead)
                return;
            if (spell.BurnDamagePerSecond > 0)
                Burn.IgniteStacking(target, spell.BurnSeconds * burnDuration, Scaled(spell.BurnDamagePerSecond, dotMultiplier), source,
                    burnStacks);
            if (spell.Slow > 0f)
                Chill.Apply(target, spell.Slow, spell.SlowSeconds);
            if (spell.ArmorBreak > 0f)
                DamageResistances.On(target.gameObject).ShredFor(ElementSpell.ArmorBreakKey, DamageType.Physical,
                    spell.ArmorBreak, ElementSpell.ArmorBreakSeconds);
            if (spell.BlindSeconds > 0f)
                Blind.Apply(target, ElementSpell.MissChance, spell.BlindSeconds);
            if (spell.PoisonDamagePerSecond > 0)
            {
                // Zehir birikir: süren zehrin süresine eklenir; iyileşme durur.
                var poison = target.TryGetComponent(out Poison existing) ? existing : target.gameObject.AddComponent<Poison>();
                poison.Extend(spell.PoisonSeconds, Scaled(spell.PoisonDamagePerSecond, dotMultiplier), 1f, source);
                target.BlockHealing(spell.HealBlock);
            }
        }

        private Projectile SpawnBolt(Vector2 position, Vector2 direction, int damage, bool critical, DamageType type,
            float knockback, float speed, float range, float scale, Sprite sprite, MagicElement? element)
        {
            var bolt = new GameObject("MageBolt");
            bolt.transform.position = position;
            bolt.transform.localScale = Vector3.one * scale;
            var body = bolt.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = bolt.AddComponent<CircleCollider2D>();
            collider.radius = 0.1f;
            collider.isTrigger = true;
            var renderer = bolt.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            if (glowMaterial != null)
                renderer.sharedMaterial = glowMaterial;

            var projectile = bolt.AddComponent<Projectile>();
            projectile.MaxDistance = range;
            projectile.Critical = critical;
            projectile.Type = type;
            projectile.ImpactSound = SfxId.None;
            projectile.Vanished += point => ShowImpact(point, element, scale);
            if (element.HasValue)
                DressBolt(bolt, renderer, element.Value, range / Mathf.Max(0.1f, speed));
            projectile.Launch(direction, speed, damage, knockback, Faction.Enemy, gameObject);
            return projectile;
        }

        /// <summary>Okun söndüğü yerde kısa bir parıltı: büyüyüp solan ok dokusu.</summary>
        private void Spark(Vector2 point, Sprite sprite, float scale)
        {
            if (!Application.isPlaying)
                return;
            var spark = new GameObject("MageBoltSpark");
            spark.transform.position = point;
            var renderer = spark.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            if (glowMaterial != null)
                renderer.sharedMaterial = glowMaterial;
            spark.AddComponent<SparkFade>().BaseScale = scale;
        }

        /// <summary>Elementin rengi (çekirdeğin çevresi; HUD yuvaları da kullanır).</summary>
        public static Color ElementColor(MagicElement element) => element switch
        {
            MagicElement.Fire => new Color(1f, 0.6f, 0.2f),
            MagicElement.Water => new Color(0.35f, 0.7f, 1f),
            MagicElement.Lightning => new Color(1f, 0.95f, 0.45f),
            MagicElement.Earth => new Color(0.75f, 0.55f, 0.3f),
            MagicElement.Steam => new Color(0.88f, 0.92f, 0.95f),
            MagicElement.Poison => new Color(0.55f, 0.9f, 0.3f),
            MagicElement.Magma => new Color(1f, 0.38f, 0.1f),
            MagicElement.Storm => new Color(0.5f, 0.9f, 1f),
            MagicElement.Thunder => new Color(0.95f, 0.75f, 1f),
            MagicElement.RotFlame => new Color(0.75f, 0.85f, 0.25f),
            MagicElement.StormCloud => new Color(0.62f, 0.68f, 0.95f),
            MagicElement.Obsidian => new Color(0.42f, 0.28f, 0.55f),
            MagicElement.Prism => new Color(1f, 0.92f, 0.98f),
            _ => new Color(0.75f, 0.95f, 1f),
        };

        private static Color ElementEdge(MagicElement element) => element switch
        {
            MagicElement.Fire => new Color(0.85f, 0.2f, 0.08f, 0.85f),
            MagicElement.Water => new Color(0.12f, 0.3f, 0.85f, 0.85f),
            MagicElement.Lightning => new Color(0.65f, 0.5f, 1f, 0.85f),
            MagicElement.Earth => new Color(0.4f, 0.26f, 0.12f, 0.9f),
            MagicElement.Steam => new Color(0.55f, 0.62f, 0.7f, 0.8f),
            MagicElement.Poison => new Color(0.25f, 0.5f, 0.12f, 0.9f),
            MagicElement.Magma => new Color(0.45f, 0.12f, 0.08f, 0.95f),
            MagicElement.Storm => new Color(0.2f, 0.35f, 0.9f, 0.9f),
            MagicElement.Thunder => new Color(0.55f, 0.3f, 0.75f, 0.9f),
            MagicElement.RotFlame => new Color(0.4f, 0.35f, 0.08f, 0.9f),
            MagicElement.StormCloud => new Color(0.25f, 0.28f, 0.6f, 0.9f),
            MagicElement.Obsidian => new Color(0.12f, 0.06f, 0.18f, 0.95f),
            MagicElement.Prism => new Color(0.95f, 0.45f, 0.8f, 0.9f),
            _ => new Color(0.35f, 0.55f, 0.95f, 0.9f),
        };

        public static Sprite BoltSprite() =>
            boltSprite != null ? boltSprite : boltSprite = DrawBolt("MageBolt", new Color(0.62f, 0.85f, 1f),
                new Color(0.45f, 0.35f, 0.95f, 0.85f));

        /// <summary>Elementin ok dokusu (baskın elementin renginde).</summary>
        public static Sprite ElementSprite(MagicElement element)
        {
            var i = (int)element;
            return elementSprites[i] != null ? elementSprites[i] :
                elementSprites[i] = DrawBolt("MageBolt_" + element, ElementColor(element), ElementEdge(element));
        }

        private static Sprite DrawBolt(string name, Color inner, Color edge)
        {
            var texture = new Texture2D(BoltPixels, BoltPixels, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var core = new Color(1f, 1f, 1f);
            var c = (BoltPixels - 1) / 2f;
            for (var y = 0; y < BoltPixels; y++)
            {
                for (var x = 0; x < BoltPixels; x++)
                {
                    var d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    texture.SetPixel(x, y, d <= 1f ? core : d <= 2f ? inner : d <= 3.1f ? edge : Color.clear);
                }
            }
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, BoltPixels, BoltPixels), new Vector2(0.5f, 0.5f), PixelsPerUnit);
            sprite.name = name;
            return sprite;
        }

        /// <summary>Kürecik: sabit hızla ilerler, büyür ve solar.</summary>
        private class MoteFly : MonoBehaviour
        {
            public Vector2 Velocity;
            public float Seconds = 0.2f;
            public float StartScale = 1f;
            public float EndScale = 1.5f;
            private float age;
            private SpriteRenderer spriteRenderer;

            private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

            private void Update()
            {
                age += Time.deltaTime;
                var t = Mathf.Clamp01(age / Seconds);
                transform.position += (Vector3)(Velocity * Time.deltaTime);
                transform.localScale = Vector3.one * Mathf.Lerp(StartScale, EndScale, t);
                if (spriteRenderer != null)
                    spriteRenderer.color = new Color(1f, 1f, 1f, 1f - t * t);
                if (t >= 1f)
                    Destroy(gameObject);
            }
        }

        /// <summary>Işın çizgisi: 0,18 sn'de incelir ve solar (beyaz çekirdek rengine doğru açılır).</summary>
        private class BeamFade : MonoBehaviour
        {
            private const float Seconds = 0.18f;
            public float Width = 0.3f;
            public Color Color = Color.white;
            private float age;
            private LineRenderer line;

            private void Awake() => line = GetComponent<LineRenderer>();

            private void Update()
            {
                age += Time.deltaTime;
                var t = Mathf.Clamp01(age / Seconds);
                var w = Width * (1f - 0.7f * t);
                line.startWidth = line.endWidth = w;
                var c = Color.Lerp(Color.white, Color, 0.6f + 0.4f * t);
                c.a = 1f - t;
                line.startColor = line.endColor = c;
                if (t >= 1f)
                    Destroy(gameObject);
            }
        }

        /// <summary>Parıltı: 0,15 sn'de iki katına büyür ve solar.</summary>
        private class SparkFade : MonoBehaviour
        {
            private const float Seconds = 0.15f;
            public float BaseScale = 1f;
            private float age;
            private SpriteRenderer spriteRenderer;

            private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

            private void Update()
            {
                age += Time.deltaTime;
                var t = Mathf.Clamp01(age / Seconds);
                transform.localScale = Vector3.one * BaseScale * (1f + t);
                if (spriteRenderer != null)
                    spriteRenderer.color = new Color(1f, 1f, 1f, 1f - t);
                if (t >= 1f)
                    Destroy(gameObject);
            }
        }
    }
}
